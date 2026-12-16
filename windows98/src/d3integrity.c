/* SPDX-License-Identifier: GPL-3.0-or-later */
#include "d3core.h"

/* Walk two independent parses in file order. No patch list, serialized
 * inventories or writer-supplied offset adjustments are trusted here. */
typedef struct {
    const D3Game *source, *result;
    const D3Options *edit;
    D3U32 before, after;
} Check;

static int preserve(Check *c,D3U32 end) {
    D3U32 n=end-c->before;
    if (end<c->before || end>c->source->size || c->after>c->result->size || n>c->result->size-c->after) return 0;
    if (!d3_equal(c->source->data+c->before,c->result->data+c->after,n)) return 0;
    c->before=end;
    c->after+=n;
    return 1;
}

static int expect(Check *c,D3U32 pos,const void *bytes,D3U32 n) {
    if (!preserve(c,pos) || n>c->result->size-c->after || !d3_equal(c->result->data+c->after,bytes,n)) return 0;
    c->before+=n;
    c->after+=n;
    return 1;
}

static int word(Check *c,D3U32 pos,D3U32 value) {
    D3U8 bytes[4];
    d3_put32(bytes,value);
    return expect(c,pos,bytes,4);
}

static int number(Check *c,D3U32 pos,float value) {
    D3U8 bytes[4];
    d3_put_float(bytes,value);
    return expect(c,pos,bytes,4);
}

static int bit(Check *c,D3U32 pos,D3U8 mask,int enabled) {
    D3U8 value=(c->source->data[pos] & ~mask) | (enabled ? mask : 0);
    return expect(c,pos,&value,1);
}

static int effect(Check *c) {
    const D3Object *obj=&c->source->object;
    int on=c->edit->cloak;
    D3U32 p=obj->effect;
    if (on<0) return 1;
    if (!obj->has_effect) {
        D3U8 bytes[167];
        if (!on) return 1;
        d3_zero(bytes,sizeof(bytes));
        bytes[0]=1;
        bytes[1]=164;
        bytes[3]=1;
        d3_put_float(bytes+7,1);
        d3_put_float(bytes+15,1e9f);
        d3_put32(bytes+59,0xffffffffu);
        d3_put_float(bytes+143,1);
        d3_put32(bytes+147,0xffffffffu);
        d3_put32(bytes+151,0xffffffffu);
        if (!expect(c,obj->effect_record,bytes,sizeof(bytes))) return 0;
        c->before=obj->end; /* only the one-byte presence flag was consumed */
        return 1;
    }
    return word(c,p,(d3_u32(c->source->data+p)&~0x1601u) | (on ? 1u : 0u)) &&
        number(c,p+12,on ? 1e9f : 0) && word(c,p+36,0) && word(c,p+40,0);
}

static int selection(const D3Options *o,int requested,int original,int first,int changed) {
    int i;
    if (requested>=first && requested<20 && (o->owned[requested] || (!changed && requested==original))) return requested;
    for (i=first; i<first+10; i++) if (o->owned[i]) return i;
    return first;
}

static int player(Check *c) {
    const D3Game *g=c->source;
    const D3Options *o=c->edit;
    D3U32 p=g->player,original=d3_u32(g->data+p+168),owned=original,permissions=d3_ship_permissions(g),mask;
    int i;
    D3U8 lives=(D3U8)o->lives,ammo[2];
    if (o->god>=0 && !word(c,p+84,(d3_u32(g->data+p+84)&~0x400001u) | (o->god ? 1u : 0u))) return 0;
    if (!word(c,p+88,(D3U32)o->score) || !number(c,p+104,o->energy) || !expect(c,p+108,&lives,1)) return 0;
    if (o->god>=0 && !number(c,p+116,o->god ? 1e9f : 0)) return 0;
    for (i=0; i<D3_WEAPON_COUNT; i++) owned=o->owned[i] ? owned | (1u<<i) : owned & ~(1u<<i);
    if (!word(c,p+168,owned)) return 0;
    for (i=0; i<D3_WEAPON_COUNT; i++) {
        d3_put16(ammo,o->ammo[i]);
        if (!expect(c,p+172+2*i,ammo,2)) return 0;
    }
    if (!word(c,p+216,selection(o,o->primary,d3_u32(g->data+p+216),0,owned!=original)) ||
        !word(c,p+228,selection(o,o->secondary,d3_u32(g->data+p+228),10,owned!=original))) return 0;
    /* Both counts must also match the independently verified item sequences. */
    if (!word(c,p+312,c->result->inventory.count) || !word(c,p+324,c->result->countermeasures.count) ||
        !number(c,p+348,o->afterburner)) return 0;
    if (o->rapid_fire>=0 && !number(c,p+448,o->rapid_fire ? .7f : 1.f)) return 0;
    if (o->prefer_black_pyro) permissions&=0xc0000000u;
    if (o->unlock_black_pyro || o->prefer_black_pyro) {
        mask=d3_ship_permission_bit(g,D3_BLACK_PYRO);
        if (!mask) return 0;
        permissions|=mask;
    }
    for (i=0; i<D3_STANDARD_SHIPS; i++) if (o->unlock_ships[i]) {
        mask=d3_ship_permission_bit(g,d3_standard_ships[i]);
        if (!mask) return 0;
        permissions|=mask;
    }
    return word(c,p+468,permissions);
}

typedef struct {
    int type,id,pickup,count,flags,seen;
    const char *name,*description; /* null description denotes an equipment toggle */
} Target;

static int targets(const D3Game *g,const D3Options *o,int cm,Target *list) {
    const D3Supply *supplies=cm ? d3_countermeasure_types : d3_cargo_items;
    const int *counts=cm ? o->countermeasure_counts : o->cargo_counts;
    int i,id,n=0;
    if (!cm) {
        if (o->cooler>=0) list[n++]=(Target){7,g->cooler_id,g->cooler_id,o->cooler,128,0,"AB Cooler",0};
        if (o->converter>=0) list[n++]=(Target){7,g->converter_id,g->converter_id,o->converter,131,0,"Energy to Shield Converter",0};
        if (o->quad>=0) list[n++]=(Target){7,g->quad_id,g->quad_id,o->quad,132,0,"Quad Laser",0};
    }
    for (i=0; i<(cm ? D3_COUNTERMEASURE_TYPES : D3_CARGO_TYPES); i++) {
        if (counts[i]<0) continue;
        id=cm ? g->countermeasure_ids[i] : g->cargo_ids[i];
        list[n++]=(Target){cm ? 5 : 7,id,cm ? g->countermeasure_pickups[i] : id,
            counts[i],cm ? 0x87 : 0x83,0,supplies[i].key,supplies[i].name};
    }
    return n;
}

static int inventory(Check *c,int cm) {
    const D3Inventory *old=cm ? &c->source->countermeasures : &c->source->inventory;
    const D3Inventory *current=cm ? &c->result->countermeasures : &c->result->inventory;
    Target list[3+D3_CARGO_TYPES+D3_COUNTERMEASURE_TYPES];
    int n=targets(c->source,c->edit,cm,list),i,j,index=0,selected=0;
    if (c->before!=old->start || c->after!=current->start) return 0;
    c->before+=4;
    c->after+=4;
    for (i=0; i<n; i++) if (list[i].id<0) return 0;
    for (i=0; i<old->count; i++) {
        const D3Item *item=&old->items[i];
        for (j=0; j<n; j++) if (list[j].type==item->type && list[j].id==item->id) break;
        if (j<n) {
            Target *t=&list[j];
            if (t->seen) return 0;
            t->seen=1;
            if (!t->count) { c->before=item->end; continue; }
            if (t->description && !word(c,item->start+20,t->count)) return 0;
        }
        if (i==old->selected) selected=index;
        if (!preserve(c,item->end) || index>=current->count || current->items[index++].end!=c->after) return 0;
    }
    for (i=0; i<n; i++) {
        const Target *t=&list[i];
        const D3Item *item;
        if (t->seen || !t->count) continue;
        if (index>=current->count || t->pickup<0) return 0;
        item=&current->items[index++];
        if (item->type!=t->type || item->id!=t->id || item->original_type!=7 || item->original_id!=t->pickup ||
            item->count!=t->count || item->flags || item->iflags!=t->flags || item->icon[0] ||
            !d3_string_equal(item->name,t->name) || !d3_string_equal(item->description,t->description ? t->description : "")) return 0;
        c->after=item->end;
    }
    if (cm && c->edit->active_countermeasure_weapon_id>=0) {
        selected=-1;
        for (i=0; i<current->count; i++) {
            if (current->items[i].type!=5 || current->items[i].id!=c->edit->active_countermeasure_weapon_id) continue;
            if (selected>=0) return 0;
            selected=i;
        }
    }
    c->before+=4;
    c->after+=4;
    return index==current->count && selected==current->selected;
}

static int guidebot(Check *c) {
    const D3Options *o=c->edit;
    D3U32 p=c->source->guidebot.offset;
    int i,requested=o->rename_guidebot || o->guidebot_chatter>=0;
    for (i=0; i<D3_GUIDEBOT_POWERUPS; i++) if (o->guidebot_counts[i]>=0) requested=1;
    if (!requested) return 1;
    if (!p || !preserve(c,p) || c->after!=c->result->guidebot.offset) return 0;
    if (o->rename_guidebot) {
        char name[8];
        d3_zero(name,sizeof(name));
        d3_string(name,sizeof(name),o->guidebot_name);
        if (!expect(c,p,name,8)) return 0;
    }
    for (i=0; i<D3_GUIDEBOT_POWERUPS; i++) if (o->guidebot_counts[i]>=0) {
        D3U8 count=(D3U8)o->guidebot_counts[i];
        if (!expect(c,p+8+i,&count,1)) return 0;
    }
    return o->guidebot_chatter<0 || bit(c,p+96,8,!o->guidebot_chatter);
}

int d3_verify_edit(const D3Game *g,const D3Options *o,const D3Game *result) {
    Check c={g,result,o,0,0};
    const D3Object *old=&g->object,*current=&result->object;
    D3U32 i;
    if (g->map!=result->map || g->map_count!=result->map_count || old->start!=current->start ||
        old->shield!=current->shield || old->battery!=current->battery || old->effect_record!=current->effect_record) return 0;
    if (o->reveal_map) {
        if (!preserve(&c,g->map)) return 0;
        for (i=0; i<g->map_count; i++) if (result->data[c.after++]!=1) return 0;
        c.before+=g->map_count;
    }
    if (!number(&c,old->shield,o->shields)) return 0;
    if (o->quad>=0 && (old->batteries!=21 || !bit(&c,old->battery+104,16,o->quad) ||
        !bit(&c,old->battery+5*108+104,16,o->quad))) return 0;
    return effect(&c) && preserve(&c,old->end) && c.after==current->end &&
        preserve(&c,g->player) && c.after==result->player && player(&c) &&
        preserve(&c,g->inventory.start) && inventory(&c,0) && inventory(&c,1) &&
        guidebot(&c) && preserve(&c,g->size) && c.after==result->size;
}
