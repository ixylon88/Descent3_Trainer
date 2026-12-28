/* SPDX-License-Identifier: GPL-3.0-or-later */
#include "d3core.h"
#include "d3text.h"
#include <float.h>
#ifdef _WIN32
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
void *d3_alloc(D3U32 bytes) { return HeapAlloc(GetProcessHeap(),HEAP_ZERO_MEMORY,bytes ? bytes : 1); }
void d3_free(void *p) { if(p)HeapFree(GetProcessHeap(),0,p); }
#else
#include <stdlib.h>
void *d3_alloc(D3U32 bytes) { return calloc(1,bytes ? bytes : 1); }
void d3_free(void *p) { free(p); }
#endif

static D3Language language=D3_ENGLISH;
/* Expand the same German resources twice. Both tables have stable pointers,
   including the embedded NULs in file filters. */
static const char *const editor_texts[][2] = {
    {"", ""},
#define D3_SPELL(de, ch) de
#define D3_TEXT(key, de, en) {de, en},
#include "d3strings.inc"
#undef D3_TEXT
#undef D3_SPELL
};
static const char *const swiss_texts[] = {
    "",
#define D3_SPELL(de, ch) ch
#define D3_TEXT(key, de, en) de,
#include "d3strings.inc"
#undef D3_TEXT
#undef D3_SPELL
};

const char *d3_text(D3Text key) {
    return language==D3_GERMAN_CH ? swiss_texts[key] : editor_texts[key][d3_is_english()];
}
int d3_is_english(void) { return language==D3_ENGLISH; }
D3Language d3_language(void) { return language; }
void d3_set_language(D3Language selected) { language=selected; }
static char decimal_separator(void) { return language==D3_GERMAN ? ',' : '.'; }

const D3Supply d3_cargo_items[D3_CARGO_TYPES] = {
    {"Forcewall", "Force Wall", 0, 1000000},
    {"GoWingNut", "Go Wingnut", 0, 1000000}
};
/* Weapon and pickup names and regular carry limits from multisafe.cpp. */
const D3Supply d3_countermeasure_types[D3_COUNTERMEASURE_TYPES] = {
    {"Chaff", "Chaff", "Chaff", 12},
    {"Betty", "Bouncing Betty", "Betty4Pack", 12},
    {"SeekerMine", "Seeker Mine", "Seeker3Pack", 12},
    {"GunBoy", "Gunboy", "GunboyPowerup", 4},
    {"ProxMine", "Proximity Mine", "ProxMinePowerup", 12}
};
const char *const d3_standard_ships[D3_STANDARD_SHIPS] = {"Pyro-GL", "Phoenix", "Magnum-AHT"};

enum {OBJ_WEAPON = 5, OBJ_POWERUP = 7, WEAPON_RECHARGE_OFFSET = 448, SHIP_PERMISSIONS_OFFSET = 468};
enum {MAX_OBJECT_IDS = 910, MAX_WEAPONS = 200, MAX_SHIPS = 30};
/* AIGame.cpp guidebot_data is pointer-free under the supported ABIs. */
enum {BOT_SIZE=992, BOT_ITEMS=8, BOT_OWNER_SLOT=40, BOT_OWNER=44, BOT_FLAGS=96, BOT_HANDLE=108, BOT_NO_CHATTER=8};
#define SHIP_PERMISSION_MASK ((1u << MAX_SHIPS) - 1u)
void d3_zero(void *p,D3U32 n) { D3U8 *d=(D3U8*)p;while(n--)*d++=0; }
void d3_copy(void *dest,const void *source,D3U32 n) { D3U8 *d=(D3U8*)dest;const D3U8 *s=(const D3U8*)source;while(n--)*d++=*s++; }
int d3_equal(const void *a,const void *b,D3U32 n) { const D3U8 *x=(const D3U8*)a,*y=(const D3U8*)b;while(n--)if(*x++!=*y++)return 0;return 1; }
D3U32 d3_length(const char *s) { D3U32 n=0;while(s[n])n++;return n; }
int d3_string_equal(const char *a,const char *b) { while(*a && *a==*b){a++;b++;}return *a==*b; }
static int lower(int c) { return c>='A' && c<='Z' ? c+32 : c; }
int d3_string_iequal(const char *a,const char *b) { while(*a && lower((D3U8)*a)==lower((D3U8)*b)){a++;b++;}return *a==*b; }
void d3_string(char *d,D3U32 cap,const char *s) { if(!cap)return;while(--cap && *s)*d++=*s++;*d=0; }
void d3_append(char *d,D3U32 cap,const char *s) { D3U32 n=d3_length(d);if(n<cap)d3_string(d+n,cap-n,s); }
D3U16 d3_u16(const D3U8 *p) { return (D3U16)(p[0]|((D3U16)p[1]<<8)); }
D3U32 d3_u32(const D3U8 *p) { return (D3U32)p[0]|((D3U32)p[1]<<8)|((D3U32)p[2]<<16)|((D3U32)p[3]<<24); }
float d3_float(const D3U8 *p) { union {D3U32 u;float f;} v;v.u=d3_u32(p);return v.f; }
void d3_put16(D3U8 *p,D3U16 n){p[0]=(D3U8)n;p[1]=(D3U8)(n>>8);}
void d3_put32(D3U8 *p,D3U32 n){int i;for(i=0;i<4;i++){p[i]=(D3U8)n;n>>=8;}}
void d3_put_float(D3U8 *p,float f){union{D3U32 u;float f;}v;v.f=f;d3_put32(p,v.u);}
int d3_finite(float f){union{D3U32 u;float f;}v;v.f=f;return (v.u&0x7f800000u)!=0x7f800000u;}

typedef struct {const D3U8 *d;D3U32 n,p;int ok;} Reader;
static Reader reader(const D3U8 *d,D3U32 n,D3U32 p){Reader r;r.d=d;r.n=n;r.p=p;r.ok=p<=n;return r;}
static int need(Reader *r,D3U32 n){if(!r->ok || r->p>r->n || n>r->n-r->p){r->ok=0;return 0;}return 1;}
static void skip(Reader *r,D3U32 n){if(need(r,n))r->p+=n;}
static int u8(Reader *r){if(!need(r,1))return 0;return r->d[r->p++];}
static int u16(Reader *r){int v;if(!need(r,2))return 0;v=d3_u16(r->d+r->p);r->p+=2;return v;}
static int i16(Reader *r){int v=u16(r);return v>32767 ? v-65536 : v;}
static D3I32 i32(Reader *r){D3U32 v;if(!need(r,4))return 0;v=d3_u32(r->d+r->p);r->p+=4;return (D3I32)v;}
static float f32(Reader *r){float v;if(!need(r,4))return 0;v=d3_float(r->d+r->p);r->p+=4;return v;}
static int boolean(Reader *r){int v=u8(r);if(v>1)r->ok=0;return v;}
static int z(Reader *r,char *dest,D3U32 cap){D3U32 n=0;int c;if(cap)dest[0]=0;while(r->ok && n<512){c=u8(r);if(!r->ok)break;if(c==0){if(cap)dest[n<cap?n:cap-1]=0;return 1;}if(cap && n<cap-1)dest[n]=(char)c;n++;}r->ok=0;return 0;}
static void sized(Reader *r){int n=i16(r);if(n<0)r->ok=0;else skip(r,(D3U32)n);}
static int fail(D3Game *g,const char *error){g->error=error;return 0;}

static int inventory(Reader *r,D3Inventory *inv){
    int i;D3Item *x;inv->start=r->p;inv->count=i32(r);
    if(inv->count<0 || inv->count>10)return 0;
    for(i=0;i<inv->count;i++){
        x=&inv->items[i];x->start=r->p;x->type=i32(r);x->original_type=i32(r);x->id=i32(r);x->original_id=i32(r);x->flags=i32(r);x->count=i32(r);
        if(x->count<1 || x->count>1000000)return 0;
        z(r,x->description,512);z(r,x->icon,512);z(r,x->name,512);x->iflags=i32(r);x->end=r->p;
    }
    inv->selected=i32(r);inv->end=r->p;
    return r->ok && inv->selected>=0 && inv->selected<(inv->count ? inv->count : 1);
}
static int object(const D3U8 *data,D3U32 size,D3U32 pos,int version,D3Object *o){
    Reader r=reader(data,size,pos);int render,n,allocated;float shield;
    d3_zero(o,sizeof(*o));o->start=pos;
    if((D3U32)i32(&r)!=0x00BADB0Bu)return 0;
    o->type=u8(&r);if(o->type==255){o->end=r.p;return r.ok;}
    if(o->type>25)return 0;
    u8(&r);if(boolean(&r))skip(&r,52);
    o->handle=(D3U32)i32(&r);o->dummy_type=u8(&r);skip(&r,4+12+12+36);n=u8(&r);skip(&r,(D3U32)n);
    o->id=i16(&r);skip(&r,4);u8(&r);u8(&r);render=u8(&r);skip(&r,2+4);
    o->shield=r.p;shield=f32(&r);if(!d3_finite(shield))return 0;
    skip(&r,3+12+4+8);n=i32(&r);if(n<0 || n>1024)return 0;
    if(n){allocated=version>=2?i32(&r):1;if(allocated<0 || allocated>1)return 0;if(allocated)skip(&r,(D3U32)n*4);}
    skip(&r,1+2+4+24+20);n=u8(&r);skip(&r,(D3U32)n);n=u8(&r);skip(&r,(D3U32)n);
    skip(&r,2);sized(&r);sized(&r);if(boolean(&r))sized(&r);sized(&r);skip(&r,4);if(render==1)skip(&r,24);
    o->batteries=u8(&r);if(o->batteries>21)return 0;o->battery=r.p;skip(&r,(D3U32)o->batteries*108);
    o->effect_record=r.p;o->has_effect=boolean(&r);
    if(o->has_effect){n=i16(&r);if(n!=164)return 0;o->effect=r.p;skip(&r,164);}
    o->end=r.p;return r.ok;
}
static int guidebot_object(const D3Game *g,D3U32 handle,D3Object *result) {
    D3U32 slot=handle&0x7ffu,player_slot=g->object.handle&0x7ffu;
    D3U32 p,i,where,end;
    D3Object obj,next;
    int found=0;
    if (slot>=1500 || slot==player_slot) return 0;
    if (slot>player_slot) {
        p=g->object.end;
        for (i=player_slot+1; i<=slot && p<g->player-2; i++) {
            if (!object(g->data,g->size,p,g->version,&obj)) return 0;
            if (i==slot) { *result=obj; return obj.handle==handle; }
            p=obj.end;
        }
        return 0;
    }
    /* Earlier object slots must join the verified player sequence. */
    for (p=g->map+g->map_count; p+11<=g->object.start; p++) {
        if (g->data[p]!=11 || d3_u32(g->data+p)!=0x00BADB0Bu || (g->data[p+4]!=2 && g->data[p+4]!=21)) continue;
        where=p+7+(g->data[p+6]==1 ? 52 : 0);
        if (where+4>g->object.start || d3_u32(g->data+where)!=handle || !object(g->data,g->size,p,g->version,&obj)) continue;
        end=obj.end;
        for (i=slot+1; i<player_slot; i++) {
            if (end>=g->object.start || !object(g->data,g->size,end,g->version,&next) ||
                (next.type!=255 && (next.handle&0x7ffu)!=i)) { end=g->size; break; }
            end=next.end;
        }
        if (end!=g->object.start) continue;
        if (found) return 0;
        *result=obj;found=1;
    }
    return found;
}
static int read_guidebot_state(const D3Game *g,D3U32 start,D3GuideBot *bot) {
    const D3U8 *bytes=g->data;
    D3U32 length=d3_u32(bytes+start+8),candidate=0,handle=0,owner,body;
    D3I32 size;
    int i,kind,id,modules,ai_game=0;
    Reader r;
    D3Object obj;
    if (length<90 || length>g->size-start) return 0;
    r=reader(bytes,start+length,start+12);
    skip(&r,4); /* timer counter */
    for (i=0; i<64; i++) if (boolean(&r)) skip(&r,34);
    while (r.ok && (size=i32(&r))!=0) {
        kind=u8(&r);
        if (kind>2) return 0;
        owner=kind==2 ? 0 : (D3U32)i32(&r);
        id=i32(&r);body=r.p;
        if (!need(&r,(D3U32)size)) return 0;
        skip(&r,(D3U32)size);
        if (kind!=0 || id!=4 || size!=BOT_SIZE || d3_u16(bytes+body+BOT_OWNER_SLOT)!=0 ||
            d3_u32(bytes+body+BOT_OWNER)!=g->object.handle || d3_u32(bytes+body+BOT_HANDLE)!=owner) continue;
        if (candidate) return 0;
        candidate=body;handle=owner;
    }
    if (!r.ok || !candidate) return 0;
    for (i=0; i<8 && bytes[candidate+i]; i++) {}
    if (i==8) return 0;
    for (i=0; i<D3_GUIDEBOT_POWERUPS; i++) if (bytes[candidate+BOT_ITEMS+i]>D3_GUIDEBOT_MAX_COUNT) return 0;
    modules=u8(&r);
    if (modules>64) return 0;
    for (i=0; i<modules; i++) {
        const char *name;
        int n=u8(&r);
        if (n<2 || !need(&r,(D3U32)n) || bytes[r.p+n-1]!=0) return 0;
        name=(const char*)bytes+r.p;
        if (d3_length(name)!=(D3U32)n-1) return 0;
        if (d3_string_iequal(name,"AIGame") || d3_string_iequal(name,"AIGame.dll")) ai_game=1;
        skip(&r,(D3U32)n);
        size=i32(&r);
        skip(&r,(D3U32)size);
    }
    if (!ai_game || !need(&r,5) || !guidebot_object(g,handle,&obj) || obj.id<0 ||
        (obj.id!=g->guidebot_id && obj.id!=g->guidebot_red_id) || (obj.type!=2 && !(obj.type==21 && obj.dummy_type==2))) return 0;
    bot->offset=candidate;
    bot->shields=d3_float(bytes+obj.shield);
    d3_string(bot->name,sizeof(bot->name),(const char*)bytes+candidate);
    bot->chatter=(d3_u32(bytes+candidate+BOT_FLAGS)&BOT_NO_CHATTER)==0;
    d3_copy(bot->counts,bytes+candidate+BOT_ITEMS,sizeof(bot->counts));
    return 1;
}
static void find_guidebot(D3Game *g) {
    D3U32 pos;
    D3GuideBot candidate,found={0};
    int signatures=0;
    g->bot_status=D3_BOT_NO_DEFINITION;
    if (g->guidebot_id<0 && g->guidebot_red_id<0) return;
    g->bot_status=D3_BOT_NO_SCRIPT;
    /* The length-delimited OSIRIS v1 directory follows the engine's visual state. */
    for (pos=g->countermeasures.end; pos+12<=g->size; pos++) {
        if (g->data[pos]!='O' || !d3_equal(g->data+pos,"OSIRIS\0\1",8)) continue;
        g->bot_status=D3_BOT_UNVERIFIED;
        if (++signatures>16) return;
        if (!read_guidebot_state(g,pos,&candidate)) continue;
        if (found.offset) { g->bot_status=D3_BOT_MULTIPLE; return; }
        found=candidate;
    }
    if (found.offset) g->bot_status=D3_BOT_AVAILABLE;
    g->guidebot=found;
}
static int snapshot(Reader *r){
    int id,cmap,type,mips,width,height,m,run;D3U32 pixels,total,w,h;
    id=u8(r);cmap=u8(r);type=u8(r);if(cmap || (type!=121 && type!=122 && type!=123))return 0;
    z(r,0,0);mips=u8(r);skip(r,9);width=u16(r);height=u16(r);skip(r,2);skip(r,(D3U32)id);
    if(width<1 || width>8192 || height<1 || height>8192 || mips<1 || mips>16)return 0;
    for(m=0;m<mips;m++){
        w=(D3U32)width>>m;h=(D3U32)height>>m;if(!w)w=1;if(!h)h=1;total=w*h;pixels=0;
        while(pixels<total && r->ok){run=u8(r);if(run==1 || run>250)return 0;if(!run)run=1;if((D3U32)run>total-pixels)return 0;skip(r,2);pixels+=(D3U32)run;}
    }
    return r->ok;
}
/* -1 is missing, -2 is ambiguous even if further matches follow. */
static void record_id(int *id,int index) {
    *id=(*id==-1) ? index : -2;
}
static int header(D3Game *g){
    Reader r=reader(g->data,g->size,0);char text[512];int table,n,i,j,index,doors,active,weather;float time;
    for(i=0;i<32;i++)if(g->data[i]==0)break;if(i==32)return 0;
    d3_string(g->description,32,(const char*)g->data);skip(&r,32);g->version=i16(&r);if(g->version<0 || g->version>2)return 0;
    if(boolean(&r) && !snapshot(&r))return 0;
    g->cooler_id=g->converter_id=g->quad_id=-1;
    g->guidebot_id=g->guidebot_red_id=-1;
    for(j=0;j<D3_CARGO_TYPES;j++)g->cargo_ids[j]=-1;
    for(j=0;j<D3_COUNTERMEASURE_TYPES;j++)g->countermeasure_ids[j]=g->countermeasure_pickups[j]=-1;
    for(table=0;table<6;table++){
        n=i16(&r);if(n<0 || n>16384 || (table==3 && n>128))return 0;
        if(table==3)g->ship_count=n;
        for(i=0;i<n;i++){
            if(!z(&r,text,512))return 0;
            if (table==0) {
                if (d3_string_iequal(text,"Afterburner")) record_id(&g->cooler_id,i);
                if (d3_string_iequal(text,"Converter")) record_id(&g->converter_id,i);
                if (d3_string_iequal(text,"QuadLaser")) record_id(&g->quad_id,i);
            }
            if (table==0 && i<MAX_OBJECT_IDS) {
                if (d3_string_iequal(text,"GuideBot")) record_id(&g->guidebot_id,i);
                if (d3_string_iequal(text,"GuideBotRed")) record_id(&g->guidebot_red_id,i);
                for (j=0; j<D3_CARGO_TYPES; j++)
                    if (d3_string_iequal(text,d3_cargo_items[j].key)) record_id(&g->cargo_ids[j],i);
                for (j=0; j<D3_COUNTERMEASURE_TYPES; j++)
                    if (d3_string_iequal(text,d3_countermeasure_types[j].pickup)) record_id(&g->countermeasure_pickups[j],i);
            }
            if (table==4 && i<MAX_WEAPONS) {
                for (j=0; j<D3_COUNTERMEASURE_TYPES; j++)
                    if (d3_string_iequal(text,d3_countermeasure_types[j].key)) record_id(&g->countermeasure_ids[j],i);
            }
            if(table==3){if(d3_length(text)>=128)return 0;d3_string(g->ships[i],128,text);}
        }
    }
    for(i=0;i<16385;i++){index=i16(&r);if(!z(&r,text,512))return 0;if(index==-1){if(text[0])return 0;break;}if(index<0)return 0;}if(i==16385)return 0;
    g->level=i16(&r);z(&r,g->mission,512);if(g->level<0 || g->level>10000 || !g->mission[0])return 0;
    skip(&r,4);time=f32(&r);if(!d3_finite(time))return 0;skip(&r,4+4+2);weather=i32(&r);if(weather<0 || weather>65536)return 0;skip(&r,(D3U32)weather);
    doors=i32(&r);active=i32(&r);if(doors<0 || doors>65536 || active<0 || active>doors)return 0;skip(&r,(D3U32)doors*4);
    g->highest_room=i16(&r);n=i16(&r);if(n<1 || n>16384 || g->highest_room< -1 || g->highest_room>=n)return 0;
    g->map_count=(D3U32)n;g->map=r.p;for(i=0;i<n;i++)if(u8(&r)>1)return 0;
    return r.ok;
}
static int valid_player(D3Game *g,D3U32 p,const D3Object *o){
    Reader r;int i,ship,primary,secondary,matcens;float energy,ab,value;
    if(p>g->size || D3_PLAYER_SIZE>g->size-p)return 0;
    for(i=0;i<20;i++)if(g->data[p+64+i]==0)break;if(i==20)return 0;
    ship=(D3I32)d3_u32(g->data+p+60);if(ship<0 || ship>=g->ship_count || !g->ships[ship][0])return 0;
    energy=d3_float(g->data+p+104);ab=d3_float(g->data+p+348);
    if(!d3_finite(energy) || energy<0 || !d3_finite(ab) || ab<0 || ab>1e6f)return 0;
    if(d3_u16(g->data+p+136)!=(o->handle&0x7ffu))return 0;
    primary=(D3I32)d3_u32(g->data+p+216);secondary=(D3I32)d3_u32(g->data+p+228);
    if(primary<0 || primary>=D3_WEAPON_COUNT || secondary<10 || secondary>=D3_WEAPON_COUNT)return 0;
    for(i=0;i<6;i++){value=d3_float(g->data+p+432+4*i);if(!d3_finite(value) || value<0 || value>1e6f)return 0;}
    r=reader(g->data,g->size,p+496);if(d3_u32(g->data+p+420))skip(&r,4);
    if(!inventory(&r,&g->inventory) || !inventory(&r,&g->countermeasures))return 0;
    if((D3I32)d3_u32(g->data+p+312)!=g->inventory.count || (D3I32)d3_u32(g->data+p+324)!=g->countermeasures.count)return 0;
    matcens=i32(&r);return r.ok && matcens>=0 && matcens<=4096;
}
int d3_parse(D3Game *g,const D3U8 *data,D3U32 size){
    D3Object o,next,best;D3U32 p,end,best_player=0;int expected,matches=0,candidates=0;
    d3_zero(g,sizeof(*g));g->data=data;g->size=size;
    if(!data || size<600 || size>D3_MAX_SAVE)return fail(g,T(UNSUPPORTED_SAVE));
    if(!header(g))return fail(g,T(HEADER_ERROR));
    for(p=g->map+g->map_count;p+7<size;p++){
        if(data[p]!=11 || data[p+1]!=219 || data[p+2]!=186 || data[p+3]!=0 || data[p+4]!=4)continue;
        if(!object(data,size,p,g->version,&o) || o.id!=0 || (o.handle&0x7ffu)>=1500 || (o.batteries!=0 && o.batteries!=21))continue;
        if(++candidates>64)return fail(g,T(POSSIBLE_OBJECTS));
        end=o.end;expected=(int)(o.handle&0x7ffu)+1;
        while(end+5<size && d3_u32(data+end)==0xBADB0Bu && expected<1500){
            if(!object(data,size,end,g->version,&next) || (next.type!=255 && (next.handle&0x7ffu)!=(D3U32)expected)){end=size;break;}
            end=next.end;expected++;
        }
        if(end+2+496>size || d3_u16(data+end)!=496)continue;
        if(valid_player(g,end+2,&o)){matches++;best=o;best_player=end+2;}
    }
    if(matches!=1)return fail(g,matches ? T(AMBIGUOUS_PLAYER) : T(NO_HISTORICAL_PLAYER));
    if(!valid_player(g,best_player,&best))return fail(g,T(PLAYER_RECHECK));
    g->player=best_player;g->object=best;d3_string(g->callsign,20,(const char*)data+best_player+64);find_guidebot(g);g->error=0;return 1;
}
const char *d3_ship(const D3Game *g){return g->ships[d3_u32(g->data+g->player+60)];}
D3U32 d3_ship_permissions(const D3Game *g){return d3_u32(g->data+g->player+SHIP_PERMISSIONS_OFFSET);}
D3U32 d3_ship_permission_bit(const D3Game *g,const char *name) {
    int i,id=-1;
    for (i=0; i<g->ship_count && i<MAX_SHIPS; i++)
        if (d3_string_iequal(g->ships[i],name)) record_id(&id,i);
    return id<0 ? 0 : 1u<<id;
}
int d3_prefers_black_pyro(const D3Game *g) {
    D3U32 bit=d3_ship_permission_bit(g,D3_BLACK_PYRO);
    return bit!=0 && (d3_ship_permissions(g) & SHIP_PERMISSION_MASK)==bit;
}
static int find_item(const D3Inventory *inventory,int type,int id) {
    int i;
    if (id<0) return -1;
    for (i=0; i<inventory->count; i++)
        if (inventory->items[i].type==type && inventory->items[i].id==id) return i;
    return -1;
}
int d3_has_item(const D3Game *g,int id){return find_item(&g->inventory,OBJ_POWERUP,id)>=0;}
int d3_supply_count(const D3Game *g,int countermeasure,int index) {
    const D3Inventory *inventory=countermeasure ? &g->countermeasures : &g->inventory;
    int id=countermeasure ? g->countermeasure_ids[index] : g->cargo_ids[index];
    int type=countermeasure ? OBJ_WEAPON : OBJ_POWERUP;
    int i,count=0;
    if (id<0) return id; /* -1 absent, -2 ambiguous */
    for (i=0; i<inventory->count; i++) {
        const D3Item *item=&inventory->items[i];
        if (item->type!=type || item->id!=id) continue;
        if (count) return D3_SUPPLY_AMBIGUOUS;
        count=item->count;
    }
    if (!count && countermeasure && g->countermeasure_pickups[index]<0)
        return g->countermeasure_pickups[index]==-2 ? D3_SUPPLY_AMBIGUOUS : D3_SUPPLY_NO_PICKUP;
    return count;
}
int d3_god(const D3Game *g){return (d3_u32(g->data+g->player+84)&1)!=0;}
int d3_cloak(const D3Game *g){return g->object.has_effect && (d3_u32(g->data+g->object.effect)&1025)!=0;}
int d3_rapid_fire(const D3Game *g){return d3_float(g->data+g->player+WEAPON_RECHARGE_OFFSET)<1.0f;}
int d3_quad(const D3Game *g){return g->object.batteries==21 && (d3_u32(g->data+g->object.battery+104)&16)!=0;}
void d3_current(const D3Game *g,D3Options *o){
    int i;D3U32 mask;d3_zero(o,sizeof(*o));
    o->energy=d3_float(g->data+g->player+104);o->shields=d3_float(g->data+g->object.shield);o->afterburner=d3_float(g->data+g->player+348);
    o->score=(D3I32)d3_u32(g->data+g->player+88);o->lives=g->data[g->player+108];
    o->primary=(D3I32)d3_u32(g->data+g->player+216);o->secondary=(D3I32)d3_u32(g->data+g->player+228);
    mask=d3_u32(g->data+g->player+168);for(i=0;i<20;i++){o->owned[i]=(D3U8)((mask>>i)&1);o->ammo[i]=d3_u16(g->data+g->player+172+2*i);}
    o->god=o->cloak=o->rapid_fire=o->cooler=o->converter=o->quad=-1;
    for(i=0;i<D3_CARGO_TYPES;i++)o->cargo_counts[i]=-1;
    for(i=0;i<D3_COUNTERMEASURE_TYPES;i++)o->countermeasure_counts[i]=-1;
    o->active_countermeasure_weapon_id=-1;
    o->guidebot_chatter=-1;
    for(i=0;i<D3_GUIDEBOT_POWERUPS;i++)o->guidebot_counts[i]=-1;
}

typedef struct {D3U32 start,length,size;const D3U8 *bytes;} Patch;
static void add_patch(Patch *p,int *n,D3U32 start,D3U32 length,const D3U8 *bytes,D3U32 size){p[*n].start=start;p[*n].length=length;p[*n].bytes=bytes;p[*n].size=size;(*n)++;}
static void remove_item(D3Inventory *inv,int type,int id) {
    int read,write=0,selected=0;
    for (read=0; read<inv->count; read++) {
        const D3Item *item=&inv->items[read];
        if (item->type==type && item->id==id) continue;
        if (read==inv->selected) selected=write;
        if (write!=read) d3_copy(&inv->items[write],item,sizeof(*item));
        write++;
    }
    inv->count=write;
    inv->selected=selected;
}
static int add_item(D3Inventory *inv,int type,int id,int pickup,int count,int flags,const char *name,const char *description) {
    D3Item *item;
    if (inv->count==D3_MAX_ITEMS) return 0;
    item=&inv->items[inv->count++];
    d3_zero(item,sizeof(*item));
    item->type=type;
    item->id=id;
    item->original_type=OBJ_POWERUP;
    item->original_id=pickup;
    item->count=count;
    item->iflags=flags;
    d3_string(item->name,D3_STRING,name);
    d3_string(item->description,D3_STRING,description);
    return 1;
}
static int equipment(D3Inventory *inv,int id,const char *name,int flags,int request,int removing) {
    int index;
    if (request<0 || (request==0)!=removing) return 1;
    if (id<0) return 0;
    index=find_item(inv,OBJ_POWERUP,id);
    if (removing && index>=0) remove_item(inv,OBJ_POWERUP,id);
    if (!removing && index<0) return add_item(inv,OBJ_POWERUP,id,id,1,flags,name,"");
    return 1;
}
static const char *set_supplies(const D3Game *g,const D3Options *options,D3Inventory *inv,int countermeasure,int removing) {
    const D3Supply *items=countermeasure ? d3_countermeasure_types : d3_cargo_items;
    const int *ids=countermeasure ? g->countermeasure_ids : g->cargo_ids;
    const int *counts=countermeasure ? options->countermeasure_counts : options->cargo_counts;
    int size=countermeasure ? D3_COUNTERMEASURE_TYPES : D3_CARGO_TYPES;
    int type=countermeasure ? OBJ_WEAPON : OBJ_POWERUP;
    enum {SELECTABLE=0x03, MISSION_ITEM=0x04, TIMEOUT_ON_SPEW=0x80};
    int flags=SELECTABLE | TIMEOUT_ON_SPEW | (countermeasure ? MISSION_ITEM : 0);
    int i;
    for (i=0; i<size; i++) {
        int count=counts[i];
        int id=ids[i];
        int index,old_count;
        if (count==-1 || (count==0)!=removing) continue;
        if (id<0) return T(SUPPLY_DEFINITION);
        index=find_item(inv,type,id);
        old_count=index<0 ? 0 : inv->items[index].count;
        if (count==old_count) continue;
        if (count<0 || (count>items[i].maximum && count>old_count)) return T(SUPPLY_RANGE);
        if (count==0) {
            remove_item(inv,type,id);
        } else if (index>=0) {
            inv->items[index].count=count;
        } else {
            int pickup=countermeasure ? g->countermeasure_pickups[i] : id;
            if (pickup<0) return T(PICKUP_DEFINITION);
            if (!add_item(inv,type,id,pickup,count,flags,items[i].key,items[i].name))
                return T(INVENTORY_FULL);
        }
    }
    return 0;
}
static void write32(D3U8 *bytes,D3U32 *p,D3U32 value){d3_put32(bytes+*p,value);*p+=4;}
static void write_z(D3U8 *bytes,D3U32 *p,const char *text){D3U32 n=d3_length(text)+1;d3_copy(bytes+*p,text,n);*p+=n;}
static D3U32 inventory_bytes(const D3Inventory *inv,D3U8 *dest){
    D3U32 p=0;int i;const D3Item *x;write32(dest,&p,(D3U32)inv->count);
    for(i=0;i<inv->count;i++){
        x=&inv->items[i];write32(dest,&p,(D3U32)x->type);write32(dest,&p,(D3U32)x->original_type);write32(dest,&p,(D3U32)x->id);write32(dest,&p,(D3U32)x->original_id);write32(dest,&p,(D3U32)x->flags);write32(dest,&p,(D3U32)x->count);
        write_z(dest,&p,x->description);write_z(dest,&p,x->icon);write_z(dest,&p,x->name);write32(dest,&p,(D3U32)x->iflags);
    }write32(dest,&p,(D3U32)inv->selected);return p;
}
/* List count and selection, plus seven integers and three strings per entry. */
#define D3_INVENTORY_BYTES (8+D3_MAX_ITEMS*(7*4+3*D3_STRING))
static void patch_inventory(const D3Game *g,const D3Inventory *inv,D3U8 *raw_count,D3U8 *bytes,Patch *patches,int *n) {
    D3U32 size=inventory_bytes(inv,bytes);
    D3U32 original_size=inv->end-inv->start;
    d3_put32(raw_count,(D3U32)inv->count);
    if (size!=original_size || !d3_equal(bytes,g->data+inv->start,size))
        add_patch(patches,n,inv->start,original_size,bytes,size);
}
static const char *edit_guidebot(const D3Game *g,const D3Options *o,D3U8 *values,D3U8 *flag_bytes,Patch *patches,int *n) {
    D3U32 offset=g->guidebot.offset,flags;
    int i,count,requested=o->rename_guidebot || o->guidebot_chatter>=0;
    for (i=0; i<D3_GUIDEBOT_POWERUPS; i++) if (o->guidebot_counts[i]!=-1) requested=1;
    if (!requested) return 0;
    if (!offset) return T(BOT_EDIT_UNAVAILABLE);
    d3_copy(values,g->data+offset,BOT_ITEMS+D3_GUIDEBOT_POWERUPS);
    if (o->rename_guidebot) {
        for (i=0; i<BOT_ITEMS && o->guidebot_name[i]; i++) {
            D3U8 ch=(D3U8)o->guidebot_name[i];
            if (ch<32 || ch==127) break;
        }
        if (i==0 || i==BOT_ITEMS || o->guidebot_name[i]) return T(BOT_NAME_RANGE);
        d3_zero(values,BOT_ITEMS);
        d3_copy(values,o->guidebot_name,(D3U32)i);
    }
    for (i=0; i<D3_GUIDEBOT_POWERUPS; i++) {
        count=o->guidebot_counts[i];
        if (count==-1) continue;
        if (count<0 || count>D3_GUIDEBOT_MAX_COUNT) return T(BOT_COUNTS_RANGE);
        values[BOT_ITEMS+i]=(D3U8)count;
    }
    if (!d3_equal(values,g->data+offset,BOT_ITEMS+D3_GUIDEBOT_POWERUPS))
        add_patch(patches,n,offset,BOT_ITEMS+D3_GUIDEBOT_POWERUPS,values,BOT_ITEMS+D3_GUIDEBOT_POWERUPS);
    if (o->guidebot_chatter>=0 && o->guidebot_chatter!=g->guidebot.chatter) {
        flags=d3_u32(g->data+offset+BOT_FLAGS);
        flags=o->guidebot_chatter ? flags & ~(D3U32)BOT_NO_CHATTER : flags | BOT_NO_CHATTER;
        d3_put32(flag_bytes,flags);
        add_patch(patches,n,offset+BOT_FLAGS,4,flag_bytes,4);
    }
    return 0;
}
int d3_edit(D3Game *g,const D3Options *o,D3Buffer *out){
    D3U8 raw[496],shield[4],effect[167],quad0[4],quad5[4];D3U8 *inv_bytes=0,*map=0;D3Inventory *lists=0;D3Game *verify=0;
    D3U8 bot_values[BOT_ITEMS+D3_GUIDEBOT_POWERUPS],bot_flags[4];
    Patch patches[10],temp;int n=0,i,j,primary,secondary,primaries=0,removing;D3U32 mask,oldmask,flags,permissions,total,source_pos,dest_pos;
    const char *error=0;out->data=0;out->size=0;
    error=edit_guidebot(g,o,bot_values,bot_flags,patches,&n);
    if (error) return fail(g,error);
    if(!d3_finite(o->energy) || o->energy<0 || !d3_finite(o->shields) || o->shields<0 || !d3_finite(o->afterburner) || o->afterburner<0 || o->afterburner>1e6f || o->lives<0 || o->lives>255)return fail(g,T(PLAYER_VALUES));
    oldmask=d3_u32(g->data+g->player+168);for(i=0;i<10;i++)if(o->owned[i])primaries++;
    if(!primaries && (oldmask&1023))return fail(g,T(PRIMARY_REQUIRED));
    permissions=d3_ship_permissions(g);
    if (o->unlock_black_pyro || o->prefer_black_pyro) {
        D3U32 bit=d3_ship_permission_bit(g,D3_BLACK_PYRO);
        if (!bit) return fail(g,T(BLACK_PYRO_MISSING));
        /* A reset leaves the user free to re-enable individual ships before saving. */
        if (o->prefer_black_pyro) permissions &= ~SHIP_PERMISSION_MASK;
        permissions |= bit;
    }
    for (i=0; i<D3_STANDARD_SHIPS; i++) {
        D3U32 bit;
        if (!o->unlock_ships[i]) continue;
        bit=d3_ship_permission_bit(g,d3_standard_ships[i]);
        if (!bit) return fail(g,T(SHIP_DEFINITION));
        permissions|=bit;
    }
    if(o->quad>=0 && g->object.batteries!=21) return fail(g,T(QUAD_UNAVAILABLE));
    lists=(D3Inventory*)d3_alloc(2*sizeof(*lists));inv_bytes=(D3U8*)d3_alloc(2*D3_INVENTORY_BYTES);verify=(D3Game*)d3_alloc(sizeof(*verify));
    if(!lists || !inv_bytes || !verify){error=T(OUT_OF_MEMORY);goto cleanup;}
    d3_copy(&lists[0],&g->inventory,sizeof(*lists));
    d3_copy(&lists[1],&g->countermeasures,sizeof(*lists));
    /* Remove first to allow replacements in a full inventory. */
    for (removing=1; removing>=0; removing--) {
        if (!equipment(&lists[0],g->cooler_id,"AB Cooler",128,o->cooler,removing) ||
            !equipment(&lists[0],g->converter_id,"Energy to Shield Converter",131,o->converter,removing) ||
            !equipment(&lists[0],g->quad_id,"Quad Laser",132,o->quad,removing)) {
            error=T(EQUIPMENT_UNAVAILABLE);goto cleanup;
        }
        error=set_supplies(g,o,&lists[0],0,removing);
        if (error) goto cleanup;
        error=set_supplies(g,o,&lists[1],1,removing);
        if (error) goto cleanup;
    }
    if (o->active_countermeasure_weapon_id>=0) {
        int selected=find_item(&lists[1],OBJ_WEAPON,o->active_countermeasure_weapon_id);
        if (selected<0) {error=T(COUNTERMEASURE_NOT_OWNED);goto cleanup;}
        lists[1].selected=selected;
    }
    if(o->quad>=0){
        flags=d3_u32(g->data+g->object.battery+104)&~16u;if(o->quad)flags|=16;d3_put32(quad0,flags);add_patch(patches,&n,g->object.battery+104,4,quad0,4);
        flags=d3_u32(g->data+g->object.battery+5*108+104)&~16u;if(o->quad)flags|=16;d3_put32(quad5,flags);add_patch(patches,&n,g->object.battery+5*108+104,4,quad5,4);
    }
    d3_copy(raw,g->data+g->player,496);d3_put_float(raw+104,o->energy);d3_put_float(raw+348,o->afterburner);d3_put32(raw+88,(D3U32)o->score);raw[108]=(D3U8)o->lives;
    d3_put32(raw+SHIP_PERMISSIONS_OFFSET,permissions);
    mask=oldmask&~0xfffffu;for(i=0;i<20;i++){if(o->owned[i])mask|=1u<<i;d3_put16(raw+172+2*i,o->ammo[i]);}d3_put32(raw+168,mask);
    primary=o->primary;secondary=o->secondary;
    /* Both fire buttons use the saved index in the same ship weapon table. */
    if(primary<0 || primary>=D3_WEAPON_COUNT || (!o->owned[primary] && (mask!=oldmask || primary!=(D3I32)d3_u32(raw+216)))){
        for(primary=0;primary<10;primary++)if(o->owned[primary])break;
        if(primary==10)primary=0;
    }
    if(secondary<10 || secondary>19 || (!o->owned[secondary] && (mask!=oldmask || secondary!=(D3I32)d3_u32(raw+228)))){for(secondary=10;secondary<20;secondary++)if(o->owned[secondary])break;if(secondary==20)secondary=10;}
    d3_put32(raw+216,(D3U32)primary);d3_put32(raw+228,(D3U32)secondary);
    if(o->god>=0){flags=d3_u32(raw+84)&~(1u|(1u<<22));if(o->god)flags|=1;d3_put32(raw+84,flags);d3_put_float(raw+116,o->god?1e9f:0);}
    /* Match the Rapid Fire pickup's weapon recharge multiplier. */
    if(o->rapid_fire>=0)d3_put_float(raw+WEAPON_RECHARGE_OFFSET,o->rapid_fire ? 0.7f : 1.0f);
    patch_inventory(g,&lists[0],raw+312,inv_bytes,patches,&n);
    patch_inventory(g,&lists[1],raw+324,inv_bytes+D3_INVENTORY_BYTES,patches,&n);
    if(o->cloak>=0 && (g->object.has_effect || o->cloak)){
        d3_zero(effect,167);effect[0]=1;d3_put16(effect+1,164);
        if(g->object.has_effect)d3_copy(effect+3,g->data+g->object.effect,164);
        else{d3_put_float(effect+3+4,1);d3_put32(effect+3+56,0xffffffffu);d3_put_float(effect+3+140,1);d3_put32(effect+3+144,0xffffffffu);d3_put32(effect+3+148,0xffffffffu);}
        flags=d3_u32(effect+3)&~(1u|512u|1024u|4096u);if(o->cloak)flags|=1;d3_put32(effect+3,flags);d3_put_float(effect+3+12,o->cloak?1e9f:0);d3_put_float(effect+3+36,0);d3_put_float(effect+3+40,0);
        add_patch(patches,&n,g->object.effect_record,g->object.has_effect?167:1,effect,167);
    }
    if(o->reveal_map){map=(D3U8*)d3_alloc(g->map_count);if(!map){error=T(OUT_OF_MEMORY);goto cleanup;}for(i=0;i<(int)g->map_count;i++)map[i]=1;add_patch(patches,&n,g->map,g->map_count,map,g->map_count);}
    d3_put_float(shield,o->shields);add_patch(patches,&n,g->object.shield,4,shield,4);add_patch(patches,&n,g->player,496,raw,496);
    for(i=0;i<n;i++)for(j=i+1;j<n;j++)if(patches[j].start<patches[i].start){temp=patches[i];patches[i]=patches[j];patches[j]=temp;}
    total=g->size;source_pos=0;
    for(i=0;i<n;i++){
        if(patches[i].start<source_pos || patches[i].start>g->size || patches[i].length>g->size-patches[i].start){error=T(OVERLAPPING_EDITS);goto cleanup;}
        source_pos=patches[i].start+patches[i].length;total=total-patches[i].length+patches[i].size;
    }
    if(total>D3_MAX_SAVE){error=T(OUTPUT_TOO_LARGE);goto cleanup;}
    out->data=(D3U8*)d3_alloc(total);if(!out->data){error=T(OUT_OF_MEMORY);goto cleanup;}out->size=total;source_pos=dest_pos=0;
    for(i=0;i<n;i++){
        d3_copy(out->data+dest_pos,g->data+source_pos,patches[i].start-source_pos);dest_pos+=patches[i].start-source_pos;
        d3_copy(out->data+dest_pos,patches[i].bytes,patches[i].size);dest_pos+=patches[i].size;source_pos=patches[i].start+patches[i].length;
    }d3_copy(out->data+dest_pos,g->data+source_pos,g->size-source_pos);
    if(!d3_parse(verify,out->data,out->size)){error=T(OUTPUT_INVALID);goto cleanup;}
    if(!d3_verify_edit(g,o,verify))error=T(EDIT_INTEGRITY);
cleanup:
    d3_free(lists);d3_free(inv_bytes);d3_free(verify);d3_free(map);
    if(error){d3_free(out->data);out->data=0;out->size=0;return fail(g,error);}g->error=0;return 1;
}

/* GAM ship pages follow manage/shippage.cpp and manage/manage.cpp in Descent 3. */
enum {
    GAM_SHIP = 6, GAM_HEADER = 5, GAM_GUNPOINTS = 8, GAM_WEAPONS = 21,
    GAM_FIRE_PATTERNS = 2*sizeof(float)+GAM_GUNPOINTS*sizeof(D3U16),
    GAM_PATTERN_SIZE = 1+5*sizeof(float),
    GAM_MASK_COUNT = GAM_FIRE_PATTERNS+GAM_GUNPOINTS*GAM_PATTERN_SIZE
};

typedef struct {
    const D3U8 *data;
    D3U32 start, end;
    int type;
} GamPage;

typedef struct {
    D3U16 ammo_limit;
    D3U32 offset, quad_mask, names_start, names_end;
} GamBattery;

typedef struct {
    GamPage page;
    char name[D3_STRING];
    GamBattery batteries[GAM_WEAPONS];
} GamShip;

static int next_gam_page(Reader *table,GamPage *page,const char **error) {
    D3U32 length;

    page->data=table->d;
    page->start=table->p;
    page->type=u8(table);
    length=(D3U32)i32(table);
    if(!table->ok || length<4 || length>table->n-page->start-1) {
        *error=T(DATA_PAGE_LENGTH);
        return 0;
    }

    page->end=page->start+1+length;
    table->p=page->end;
    return 1;
}

static int read_gam_ship(const GamPage *page,GamShip *ship,const char **error) {
    Reader input=reader(page->data,page->end,page->start+GAM_HEADER);
    int version=i16(&input),slot,i;
    D3I32 ammo_limit;
    GamBattery *battery;

    if(version<1 || version>6) {
        *error=T(SHIP_VERSION);
        return 0;
    }

    ship->page=*page;
    z(&input,ship->name,sizeof(ship->name));
    for(i=0;i<6;i++)
        z(&input,0,0); /* Cockpit, HUD, and four models. */
    skip(&input,8+68+12); /* LOD distances, physics, size, armor, and flags. */

    for(slot=0;slot<GAM_WEAPONS;slot++) {
        battery=&ship->batteries[slot];
        u8(&input);
        for(i=0;i<3;i++)
            z(&input,0,0); /* Firing sound, release sound, and pickup name. */

        ammo_limit=i32(&input);
        if(ammo_limit<0 || ammo_limit>65535) {
            *error=T(AMMO_LIMIT);
            return 0;
        }
        battery->ammo_limit=(D3U16)ammo_limit;
        battery->offset=input.p;
        skip(&input,version>=6?211:210);
        battery->quad_mask=input.p-1;

        for(i=0;i<GAM_GUNPOINTS;i++)
            z(&input,0,0); /* Launch sound names for the firing patterns. */

        battery->names_start=input.p;
        for(i=0;i<GAM_GUNPOINTS;i++)
            z(&input,0,0); /* Projectile names. */
        battery->names_end=input.p;
    }

    if(!input.ok || input.p!=input.n) {
        *error=T(SHIP_CORRUPT);
        return 0;
    }
    return 1;
}

/* GAM reader entry point used by "Load ship limits". The mod exporter reads the same pages. */
int d3_limits_table(const D3U8 *data,D3U32 size,const char *name,D3U16 caps[21],int *found,const char **error) {
    Reader table=reader(data,size,0);
    GamPage page;
    GamShip ship;
    int i;

    *error=0;
    while(table.p<table.n) {
        if(!next_gam_page(&table,&page,error))
            return 0;
        if(page.type!=GAM_SHIP)
            continue;
        if(!read_gam_ship(&page,&ship,error))
            return 0;

        if(d3_string_iequal(ship.name,name)) {
            for(i=0;i<GAM_WEAPONS;i++)
                caps[i]=ship.batteries[i].ammo_limit;
            *found=1;
        }
    }
    return 1;
}

const char *d3_mod_ship_name(int index) {
    return index<D3_STANDARD_SHIPS ? d3_standard_ships[index] : D3_BLACK_PYRO;
}

static int collect_mod_ships(const D3Buffer *data,GamShip ships[D3_MOD_SHIPS],const char **error) {
    Reader table=reader(data->data,data->size,0);
    GamPage page;
    GamShip ship;
    int i;

    while(table.p<table.n) {
        if(!next_gam_page(&table,&page,error))
            return 0;
        if(page.type!=GAM_SHIP)
            continue;
        if(!read_gam_ship(&page,&ship,error))
            return 0;

        for(i=0;i<D3_MOD_SHIPS;i++)
            if(d3_string_iequal(ship.name,d3_mod_ship_name(i)))
                d3_copy(&ships[i],&ship,sizeof(ship));
    }
    return 1;
}

int d3_valid_mod_backup(const D3Buffer *table,const char **error) {
    GamShip ships[D3_MOD_SHIPS];
    int i;
    d3_zero(ships,sizeof(ships));
    if(!collect_mod_ships(table,ships,error)) return 0;
    for(i=0;i<D3_MOD_SHIPS;i++) if(ships[i].page.data) return 1;
    *error=T(MOD_TABLE_MISSING);
    return 0;
}

static D3U32 firing_mask(D3U32 battery,int pattern) {
    return battery+GAM_FIRE_PATTERNS+pattern*GAM_PATTERN_SIZE;
}

static Reader firing_sounds(const GamShip *ship,const GamBattery *battery) {
    return reader(ship->page.data,battery->names_start,battery->quad_mask+1);
}

static D3U32 firing_sounds_end(const GamShip *ship,const GamBattery *battery,int count) {
    Reader names=firing_sounds(ship,battery);
    int i;

    for(i=0;i<count;i++)
        z(&names,0,0);
    return names.p;
}

static const D3U8 *secondary_firing_sound(const GamShip *ship,const GamBattery *battery) {
    const D3U8 *data=ship->page.data;
    Reader names=firing_sounds(ship,battery);
    int count=data[battery->offset+GAM_MASK_COUNT],i;

    if(count<1 || count>GAM_GUNPOINTS)
        return 0;

    for(i=0;i<count;i++) {
        const D3U8 *name=data+names.p;
        z(&names,0,0);
        if(*name && data[firing_mask(battery->offset,i)])
            return name;
    }
    return 0;
}

static const D3U8 *mod_projectile(const GamShip *ship,int weapon,D3U32 *length,const char **error) {
    const GamBattery *battery=&ship->batteries[weapon];
    const D3U8 *data=ship->page.data;
    Reader names=reader(data,battery->names_end,battery->names_start);
    int count=data[battery->offset+GAM_MASK_COUNT],active=0,i;
    D3U32 start;

    if(count<1 || count>GAM_GUNPOINTS) {
        *error=T(MOD_FIRE_MASK);
        return 0;
    }

    for(i=0;i<count;i++)
        active|=data[firing_mask(battery->offset,i)];

    for(i=0;i<GAM_GUNPOINTS;i++) {
        start=names.p;
        z(&names,0,0);
        if((active & (1<<i)) && names.p-start>1) {
            *length=names.p-start;
            return data+start;
        }
    }

    *error=T(MOD_PROJECTILE);
    return 0;
}

static int valid_laser_energy(float cost) {
    return d3_finite(cost) && cost>0 && cost<=FLT_MAX/2;
}

int d3_parse_laser_energy(const char *text,float *cost) {
    return d3_number(text,cost) && valid_laser_energy(*cost);
}

static D3ModChoice read_mod_choice(const GamShip *ship) {
    D3ModChoice result={.weapon=-1};
    const D3U8 *data=ship->page.data,*name,*projectile;
    const GamBattery *laser=&ship->batteries[0];
    D3U32 length,size;
    int count,quad,i,pattern;
    float energy;
    const char *error;

    if(!data)
        return result;

    energy=d3_float(data+laser->offset);
    count=data[laser->offset+GAM_MASK_COUNT];
    if(!valid_laser_energy(energy) ||
       d3_float(data+laser->offset+4)!=0 || count<1 || count>GAM_GUNPOINTS)
        return result;

    /* The exporter names one secondary projectile at every laser gunpoint. */
    name=data+laser->names_start;
    length=d3_length((const char *)name)+1;
    if(length<2 || laser->names_end-laser->names_start!=GAM_GUNPOINTS*length)
        return result;
    for(i=1;i<GAM_GUNPOINTS;i++)
        if(!d3_equal(name,name+i*length,length))
            return result;

    for(i=10;i<D3_WEAPON_COUNT;i++) {
        projectile=mod_projectile(ship,i,&size,&error);
        if(projectile && size==length && d3_string_iequal((const char *)projectile,(const char *)name)) {
            const D3U8 *sound=secondary_firing_sound(ship,&ship->batteries[i]);
            D3U32 sound_size=sound?d3_length((const char *)sound)+1:0;
            Reader laser_sounds=firing_sounds(ship,laser);

            result.weapon=i;
            result.energy=energy;
            quad=data[laser->quad_mask];
            result.quad_without_upgrade=quad!=0;
            result.use_secondary_firing_sound=sound!=0;
            for(pattern=0;pattern<count;pattern++) {
                D3U32 start=laser_sounds.p;
                z(&laser_sounds,0,0);
                if(result.use_secondary_firing_sound &&
                   (laser_sounds.p-start!=sound_size || !d3_equal(data+start,sound,sound_size)))
                    result.use_secondary_firing_sound=0;
                if(data[firing_mask(laser->offset,pattern)]!=quad)
                    result.quad_without_upgrade=0;
            }
            result.can_enable_secondary_firing_sound=sound && !result.use_secondary_firing_sound;
            break;
        }
    }
    return result;
}

/* A stock primary cycle contains one mask per step. Zero wait leaves
 * the receiving ship's Fusion charge/release timing intact. */
typedef struct {
    int mode,slot;
    const char *projectile;
    float cost,first_wait,next_wait;
    int count;
    D3U8 steps[6];
} PrimaryCycle;

static const PrimaryCycle primary_cycles[]={
    {D3_PYRO_MICROWAVE,2,"Raygun",.2f,.1f,.1f,2,{8,16}},
    {D3_PHOENIX_MICROWAVE,2,"Raygun",.25f,.16f,.16f,4,{4,8,16,2}},
    {D3_MAGNUM_MICROWAVE,2,"Raygun",.3f,.1f,.1f,2,{5,2}},
    {D3_BLACK_MICROWAVE,2,"Raygun",.2f,.095f,.095f,2,{24,24}},
    {D3_TRIPLE_FUSION,4,"Fusion",6,0,0,1,{7}},
    {D3_DOUBLE_VAUSS,1,"Vauss",34,.22f,.22f,1,{6}},
    {D3_MAGNUM_SUPER,5,"Laser Level 5 -Yellow",.3f,.24f,.24f,2,{12,18}},
    {D3_BLACK_PLASMA,3,"Plasma",.1f,.31f,.0725f,6,{6,6,6,6,6,6}}
};

typedef struct {
    const GamBattery *battery;
    const D3U8 *data;
    int slot,count,mask,usage,active,alternate_pairs,restore;
    D3U32 pair_start,extra_start,extra_end;
    const PrimaryCycle *cycle;
    D3U8 steps[6];
    D3U32 sound_start,sound_end,sound_size;
    const D3U8 *fusion_timing;
    float cost;
} GamPattern;

static int alternative_salvo(int mode) {
    if(mode & D3_MICROWAVES) return D3_MICROWAVES & ~mode;
    switch(mode) {
    case D3_PAIR_CONCUSSION: return D3_MAGNUM_FOUR;
    case D3_MAGNUM_FOUR: return D3_PAIR_CONCUSSION;
    case D3_PAIR_HOMING: return D3_FOUR_HOMING;
    case D3_FOUR_HOMING: return D3_PAIR_HOMING;
    case D3_PAIR_FRAG: return D3_FOUR_FRAG;
    case D3_FOUR_FRAG: return D3_PAIR_FRAG;
    case D3_PAIR_NAPALM: return D3_FOUR_NAPALM;
    case D3_FOUR_NAPALM: return D3_PAIR_NAPALM;
    default: return 0;
    }
}

static int needs_extra_points(int mode) {
    return mode==D3_FOUR_HOMING || mode==D3_FOUR_FRAG || mode==D3_FOUR_NAPALM;
}

static int salvo_step(const GamPattern *pattern,int index) {
    return pattern->alternate_pairs ? (index%2 ? 0x18 : 0x06) : pattern->mask;
}

static int single_point(int mask) {
    return mask && !(mask & (mask-1));
}

static int valid_salvo_cost(int mode,float cost) {
    return d3_finite(cost) && cost>=0 && ((mode & D3_ENERGY_PATTERNS) ||
        (cost<=65535 && (D3U32)cost==cost));
}

int d3_parse_salvo_cost(int mode,const char *text,float *value) {
    D3I32 ammo;
    if (mode & D3_ENERGY_PATTERNS) return d3_number(text,value) && valid_salvo_cost(mode,*value);
    if (!d3_integer(text,0,65535,&ammo)) return 0;
    *value=(float)ammo;
    return 1;
}

static int battery_flags(const GamShip *ship,const GamBattery *battery) {
    const D3U8 *data=ship->page.data;
    return d3_u16(data+ship->page.start+5)>=6 ? d3_u16(data+battery->quad_mask-2) : data[battery->quad_mask-1];
}

static int inspect_primary(const GamShip *ship,const PrimaryCycle *cycle,GamPattern *p) {
    int slot=cycle->slot,i,points=0;
    int phoenix=d3_string_iequal(ship->name,"Phoenix"),magnum=d3_string_iequal(ship->name,"Magnum-AHT");
    int black=d3_string_iequal(ship->name,"Black Pyro"),stock_count=1;
    const D3U8 *data=ship->page.data;
    const GamBattery *b=&ship->batteries[slot];
    D3U8 stock[6]={6};
    Reader names;

    d3_zero(p,sizeof(*p));
    p->cycle=cycle;p->slot=slot;p->data=data;p->battery=b;
    p->count=data[b->offset+GAM_MASK_COUNT];
    if(p->count<1 || p->count>6 || battery_flags(ship,b)!=(slot==1 ? 0x40 : 0) ||
       data[b->quad_mask]!=(slot==5 ? 0x1e : 0)) return 0;

    d3_copy(p->steps,cycle->steps,cycle->count);
    switch(slot) {
    case 1:
        if(magnum) stock[0]=p->steps[0]=24;
        else if(!phoenix) {stock[0]=4;stock[1]=2;stock_count=2;}
        break;
    case 2: {
        const PrimaryCycle *original=&primary_cycles[phoenix ? 1 : magnum ? 2 : black ? 3 : 0];
        stock_count=original->count;
        d3_copy(stock,original->steps,stock_count);
        break;
    }
    case 3: if(black) {stock_count=cycle->count;d3_copy(stock,cycle->steps,stock_count);} break;
    case 4:
        if(phoenix) {stock[0]=24;p->steps[0]=0x19;}
        if(magnum) stock[0]=7;
        break;
    case 5: if(magnum) {stock_count=cycle->count;d3_copy(stock,cycle->steps,stock_count);} break;
    default: return 0;
    }
    p->active=p->count==cycle->count;
    for(i=0;i<p->count;i++) {
        int step=data[firing_mask(b->offset,i)];
        if(step!=p->steps[i]) p->active=0;
        points|=step;
    }
    if(!p->active) {
        if(p->count!=stock_count) return 0;
        for(i=0;i<p->count;i++) if(data[firing_mask(b->offset,i)]!=stock[i]) return 0;
    }
    for(i=0;i<cycle->count;i++) points|=p->steps[i];
    names=reader(data,b->names_end,b->names_start);
    for(i=0;i<GAM_GUNPOINTS;i++) {
        const char *name=(const char *)(data+names.p);
        z(&names,0,0);
        if((points & (1<<i)) && !d3_string_iequal(name,cycle->projectile)) return 0;
    }
    p->usage=slot==1 ? 4 : 0;
    p->cost=p->active ? d3_float(data+b->offset+p->usage) : cycle->cost;
    if(!valid_salvo_cost(cycle->mode,p->cost)) return 0;

    /* Repeat the recipient's sound only over unused Default entries. */
    if(cycle->count>p->count) {
        const char *first=(const char *)(data+b->quad_mask+1);
        names=firing_sounds(ship,b);
        z(&names,0,0);
        p->sound_size=names.p-b->quad_mask-1;
        for(i=1;i<cycle->count;i++) {
            const char *sound=(const char *)(data+names.p);
            if(i==p->count) p->sound_start=names.p;
            z(&names,0,0);
            if(i<p->count ? !d3_string_equal(first,sound) : !d3_string_iequal(sound,"Default")) return 0;
        }
        p->sound_end=names.p;
    }
    return names.ok;
}

static int inspect_pattern(const GamShip *ship,int mode,GamPattern *pattern) {
    int slot,flags,i,masks[4],mask=0,extend=0,placeholders=0;
    const char *projectile;
    const GamBattery *battery;
    const D3U8 *data;
    Reader names;

    if (!ship || !ship->page.data) return 0;
    for(i=0;i<(int)(sizeof(primary_cycles)/sizeof(primary_cycles[0]));i++)
        if(primary_cycles[i].mode==mode) return inspect_primary(ship,&primary_cycles[i],pattern);
    switch (mode) {
    case D3_TRIPLE_NAPALM: slot=7;projectile="Napalm";break;
    case D3_TRIPLE_OMEGA: slot=9;projectile="Omega";break;
    case D3_PAIR_CONCUSSION: case D3_MAGNUM_FOUR: slot=10;projectile="Concussion";break;
    case D3_PAIR_HOMING: case D3_FOUR_HOMING: slot=11;projectile="Homing";break;
    case D3_PAIR_FRAG: case D3_FOUR_FRAG: slot=15;projectile="Frag";break;
    case D3_PAIR_NAPALM: case D3_FOUR_NAPALM: slot=17;projectile="NapalmRocket";break;
    default: return 0;
    }

    data=ship->page.data;
    battery=&ship->batteries[slot];
    flags=battery_flags(ship,battery);
    if (flags & 0x110) return 0; /* guided and user-detonated modes */
    d3_zero(pattern,sizeof(*pattern));
    pattern->data=data;
    pattern->slot=slot;
    pattern->battery=battery;
    pattern->count=data[battery->offset+GAM_MASK_COUNT];
    if (pattern->count<1 || pattern->count>4) return 0;
    for (i=0; i<pattern->count; i++) {
        masks[i]=data[firing_mask(battery->offset,i)];
        mask|=masks[i];
    }
    if (mode==D3_TRIPLE_NAPALM) {
        /* Primary spray uses points 0/3/4 on the Magnum, 0/1/2 elsewhere.
         * The secondary Napalm Rocket has its own battery in slot 17. */
        int magnum=d3_string_iequal(ship->name,"Magnum-AHT");
        int initial=d3_string_iequal(ship->name,"Phoenix") ? 1 : 6;
        pattern->mask=magnum ? 0x19 : 7;
        pattern->active=mask==pattern->mask;
        if (pattern->count!=1 || (flags & 0x41)!=0x41 || (!pattern->active && (magnum || mask!=initial))) return 0;
        pattern->usage=4;
        pattern->cost=9;
    } else if (mode==D3_TRIPLE_OMEGA) {
        int pair=d3_string_iequal(ship->name,"Phoenix") ? 0x18 : 6;
        if (pattern->count!=1 || (mask!=pair && mask!=(pair|1))) return 0;
        pattern->mask=pair|1;
        pattern->active=mask==pattern->mask;
        pattern->usage=0;
        pattern->cost=.3f;
    } else {
        int magnum=d3_string_iequal(ship->name,"Magnum-AHT");
        int four=mode==D3_MAGNUM_FOUR || needs_extra_points(mode);
        int four_steps=magnum && slot==10 && pattern->count==4 && mask==0x1e;
        int two_points=single_point(mask & (mask-1));
        if (four && !magnum) return 0;
        if (four && slot!=10) {
            if (pattern->count!=2 || (mask!=6 && mask!=0x1e)) return 0;
            extend=mask==6;
        } else if (!four_steps && (four || !two_points)) return 0;
        pattern->mask=four ? 0x1e : mask;
        pattern->alternate_pairs=four_steps && !four;
        pattern->active=1;
        for (i=0; i<pattern->count; i++) if (masks[i]!=salvo_step(pattern,i)) pattern->active=0;
        if (!pattern->active) {
            if (pattern->count!=(four_steps ? 4 : 2) || (!four_steps && !two_points) ||
                d3_float(data+battery->offset+4)!=1) return 0;
            for (i=0; i<pattern->count; i++) if (!single_point(masks[i])) return 0;
        }
        pattern->cost=four ? 4 : 2;
        pattern->usage=4;
    }

    if (pattern->active) pattern->cost=d3_float(data+battery->offset+pattern->usage);
    names=reader(data,battery->names_end,battery->names_start);
    for (i=0; i<GAM_GUNPOINTS; i++) {
        const char *name=(const char *)(data+names.p);
        if (i==1) pattern->pair_start=names.p;
        if (i==3) pattern->extra_start=names.p;
        z(&names,0,0);
        if (!(pattern->mask & (1<<i)) || d3_string_iequal(name,projectile)) continue;
        if (!extend || (i!=3 && i!=4) || !d3_string_iequal(name,"Laser")) return 0;
        pattern->extra_end=names.p;
        placeholders++;
    }
    return names.ok && placeholders!=1;
}

static D3U32 pattern_size(const GamPattern *pattern) {
    D3U32 size=pattern->battery->names_end-pattern->battery->offset;
    if (!pattern->restore && pattern->sound_end)
        size=size-(pattern->sound_end-pattern->sound_start)+(pattern->cycle->count-pattern->count)*pattern->sound_size;
    if (!pattern->restore && pattern->extra_end)
        size=size-(pattern->extra_end-pattern->extra_start)+(pattern->extra_start-pattern->pair_start);
    return size;
}

static void write_pattern(D3U8 *dest,const GamPattern *pattern) {
    int i;
    const GamBattery *b=pattern->battery;
    const D3U8 *data=pattern->data;
    if (!pattern->restore && pattern->sound_end) {
        D3U32 pos=pattern->sound_start-b->offset;
        d3_copy(dest,data+b->offset,pos);
        for(i=pattern->count;i<pattern->cycle->count;i++) {
            d3_copy(dest+pos,data+b->quad_mask+1,pattern->sound_size);
            pos+=pattern->sound_size;
        }
        d3_copy(dest+pos,data+pattern->sound_end,b->names_end-pattern->sound_end);
    } else if (!pattern->restore && pattern->extra_end) {
        /* Copy exact projectile spellings from points 1 and 2 over the two Laser placeholders. */
        D3U32 prefix=pattern->extra_start-b->offset,pair=pattern->extra_start-pattern->pair_start;
        d3_copy(dest,data+b->offset,prefix);
        d3_copy(dest+prefix,data+pattern->pair_start,pair);
        d3_copy(dest+prefix+pair,data+pattern->extra_end,b->names_end-pattern->extra_end);
    } else d3_copy(dest,data+b->offset,b->names_end-b->offset);
    if(pattern->fusion_timing) for(i=0;i<GAM_GUNPOINTS;i++) {
        D3U32 pos=firing_mask(0,i)+1;
        d3_copy(dest+pos,pattern->fusion_timing+pos,4);
    }
    if (pattern->restore) return;
    if(pattern->cycle) {
        const PrimaryCycle *cycle=pattern->cycle;
        dest[GAM_MASK_COUNT]=(D3U8)cycle->count;
        for(i=0;i<cycle->count;i++) {
            D3U32 pos=firing_mask(0,i);
            dest[pos]=pattern->steps[i];
            if(cycle->first_wait>0) d3_put_float(dest+pos+1,i ? cycle->next_wait : cycle->first_wait);
        }
    } else for (i=0; i<pattern->count; i++) dest[firing_mask(0,i)]=(D3U8)salvo_step(pattern,i);
    d3_put_float(dest+pattern->usage,pattern->cost);
}

/* Require an exact match to the transformed template, including timing,
 * launch sounds and point assignments, before offering a reset or switch. */
static int can_restore_pattern(const GamPattern *current,const GamShip *stock,int mode,GamPattern *original) {
    const GamBattery *a=current->battery;
    D3U32 size=a->names_end-a->offset;
    D3U8 *expected;
    int matches;
    if (!current->active || !valid_salvo_cost(mode,current->cost) ||
        !inspect_pattern(stock,mode,original) || original->active || current->mask!=original->mask ||
        (!current->cycle && current->count!=original->count) || a->ammo_limit!=original->battery->ammo_limit ||
        size!=pattern_size(original)) return 0;
    /* Descent 3 overrides these Fusion waits on load. Keep the overlay's own
       waits when restoring a template from another release. */
    if(mode==D3_TRIPLE_FUSION && (d3_string_iequal(stock->name,"Pyro-GL") || d3_string_iequal(stock->name,"Phoenix")))
        original->fusion_timing=current->data+a->offset;
    expected=d3_alloc(size);
    if (!expected) return 0;
    original->cost=current->cost;
    write_pattern(expected,original);
    matches=d3_equal(current->data+a->offset,expected,size);
    d3_free(expected);
    return matches;
}

static int resolve_pattern(const GamShip *ship,const GamShip *stock,int mode,GamPattern *pattern) {
    GamPattern current,original;
    int alternatives=alternative_salvo(mode),other;
    /* Check all four Concussion assignments on the current ship, including
     * when switching widths on an imported pair. */
    if (needs_extra_points(mode) && !inspect_pattern(ship,D3_MAGNUM_FOUR,&current) &&
        (!inspect_pattern(ship,D3_PAIR_CONCUSSION,&current) || current.mask!=0x1e)) return 0;
    if (inspect_pattern(ship,mode,pattern)) return 1;
    /* Start a width switch from stock to restore unused names on 4 -> 2. */
    for(other=1;stock && other<(1<<D3_SALVO_COUNT);other<<=1)
        if((alternatives & other) && inspect_pattern(ship,other,&current) &&
           can_restore_pattern(&current,stock,other,&original))
            return inspect_pattern(stock,mode,pattern) && !pattern->active;
    return 0;
}

static int edit_patterns(D3Buffer *out,const GamShip *ship,const GamShip *stock,const D3ModChoice *choice) {
    int index,mode,requested=choice->salvos | choice->restore_salvos;
    GamPattern edits[GAM_WEAPONS],pattern,original;
    D3U32 size=out->size,src=0,dest=0;
    D3U8 *data;
    if (!requested) return 1;
    if ((choice->salvos & choice->restore_salvos) || (requested & ~((1<<D3_SALVO_COUNT)-1))) return 0;
    d3_zero(edits,sizeof(edits));
    for (index=0,mode=1; index<D3_SALVO_COUNT; index++,mode<<=1) {
        const GamBattery *current;
        int restore=choice->restore_salvos & mode,switching=choice->salvos & alternative_salvo(mode);
        float cost;
        if (!(requested & mode)) continue;
        if ((!restore && switching) || !resolve_pattern(ship,stock,mode,&pattern)) return 0;
        current=&ship->batteries[pattern.slot];
        cost=(choice->cost_mask & mode) ? choice->salvo_costs[index] : pattern.cost;
        if (!restore && !valid_salvo_cost(mode,cost)) return 0;
        if (restore || pattern.active) {
            if (!restore && pattern.cost==cost) continue;
            if (!can_restore_pattern(&pattern,stock,mode,&original)) return 0;
            if (switching) continue; /* One replacement for the entire battery. */
            pattern=original;
        }
        pattern.restore=restore;
        pattern.cost=cost;
        edits[pattern.slot]=pattern;
        size=size-(current->names_end-current->offset)+pattern_size(&pattern);
    }
    /* Process slots in file order. Positions in the input still account for
     * variable-length Laser names and sounds, but no secondary edits yet. */
    data=d3_alloc(size);
    if (!data) return 0;
    for (index=0; index<GAM_WEAPONS; index++) {
        const GamBattery *current=&ship->batteries[index];
        D3U32 offset;
        if (!edits[index].battery) continue;
        offset=out->size-(ship->page.end-current->offset);
        d3_copy(data+dest,out->data+src,offset-src);
        dest+=offset-src;
        write_pattern(data+dest,&edits[index]);
        dest+=pattern_size(&edits[index]);
        src=offset+current->names_end-current->offset;
    }
    d3_copy(data+dest,out->data+src,out->size-src);
    d3_put32(data+1,size-1);
    d3_free(out->data);
    out->data=data;
    out->size=size;
    return 1;
}

int d3_read_mod_configuration(const D3Buffer *base,const D3Buffer *extra,const D3Buffer *original_extra,
                              D3ModChoice choices[D3_MOD_SHIPS],
                              D3ModInfo sounds[D3_MOD_SHIPS],const char **error) {
    GamShip ships[D3_MOD_SHIPS],stock[D3_MOD_SHIPS],reference[D3_MOD_SHIPS];
    int i,weapon,mode,index;

    *error=0;
    d3_zero(ships,sizeof(ships));
    if(!collect_mod_ships(extra,ships,error))
        return 0;
    for(i=0;i<D3_MOD_SHIPS;i++)
        choices[i]=read_mod_choice(&ships[i]);

    if(!sounds)
        return 1;

    d3_zero(sounds,sizeof(*sounds)*D3_MOD_SHIPS);
    d3_zero(stock,sizeof(stock));
    if(base && !collect_mod_ships(base,stock,error))
        return 0;
    d3_copy(reference,stock,sizeof(reference));
    if(original_extra && !collect_mod_ships(original_extra,reference,error))
        return 0;
    for(i=0;i<D3_MOD_SHIPS;i++) {
        const GamShip *ship=ships[i].page.data?&ships[i]:&stock[i];
        if(!ship->page.data)
            continue;
        for(index=0,mode=1;index<D3_SALVO_COUNT;index++,mode<<=1) {
            GamPattern pattern,original;
            if(!resolve_pattern(ship,&reference[i],mode,&pattern)) continue;
            choices[i].salvo_costs[index]=pattern.cost;
            if(!pattern.active) sounds[i].available|=mode;
            else if(can_restore_pattern(&pattern,&reference[i],mode,&original)) {
                sounds[i].available|=mode;
                choices[i].salvos|=mode;
                choices[i].cost_mask|=mode;
            } else sounds[i].built_in|=mode;
        }
        if(sounds[i].available & D3_MICROWAVES) {
            const GamShip *source=(choices[i].salvos & D3_MICROWAVES) ? &reference[i] : ship;
            sounds[i].original_microwave_cost=d3_float(source->page.data+source->batteries[2].offset);
        }
        for(weapon=10;weapon<D3_WEAPON_COUNT;weapon++) {
            const D3U8 *name=secondary_firing_sound(ship,&ship->batteries[weapon]);
            if(name)
                d3_string(sounds[i].names[weapon-10],D3_STRING,(const char *)name);
        }
    }
    return 1;
}

static int patch_gam_ship(const GamShip *ship,const GamShip *standard,const GamShip *sound_template,
                          const D3ModChoice *choice,float energy,D3Buffer *out,const char **error) {
    const D3U8 *data=ship->page.data,*projectile,*sounds,*launch_sound;
    const GamBattery *laser=&ship->batteries[0];
    D3U32 name_size,prefix,tail,battery,flags,sounds_end,sound_size,pos;
    int count,quad,normal=0,i,sound_copies=1;

    if(!data) {
        *error=T(MOD_SHIP_MISSING);
        return 0;
    }

    count=data[laser->offset+GAM_MASK_COUNT];
    quad=data[laser->quad_mask];
    if(count<1 || count>GAM_GUNPOINTS || !quad) {
        *error=T(MOD_FIRE_MASK);
        return 0;
    }
    for(i=0;i<count;i++)
        normal|=data[firing_mask(laser->offset,i)];
    if(!normal) {
        *error=T(MOD_FIRE_MASK);
        return 0;
    }

    projectile=mod_projectile(ship,choice->weapon,&name_size,error);
    if(!projectile)
        return 0;

    sounds_end=firing_sounds_end(ship,laser,count);
    sounds=data+laser->quad_mask+1;
    sound_size=sounds_end-laser->quad_mask-1;
    launch_sound=choice->use_secondary_firing_sound?secondary_firing_sound(ship,&ship->batteries[choice->weapon]):0;
    if(launch_sound) {
        /* Normal and Quad firing both use the sound of the current pattern. */
        sounds=launch_sound;
        sound_size=d3_length((const char *)sounds)+1;
        sound_copies=count;
    } else if(sound_template && sound_template->page.data) {
        const GamBattery *stock_laser=&sound_template->batteries[0];
        const D3U8 *stock_data=sound_template->page.data;

        if(stock_data[stock_laser->offset+GAM_MASK_COUNT]==count) {
            sounds=stock_data+stock_laser->quad_mask+1;
            sound_size=firing_sounds_end(sound_template,stock_laser,count)-stock_laser->quad_mask-1;
        }
    }

    prefix=laser->quad_mask+1-ship->page.start;
    tail=ship->page.end-laser->names_end;
    out->size=prefix+sound_copies*sound_size+(laser->names_start-sounds_end)+GAM_GUNPOINTS*name_size+tail;
    out->data=d3_alloc(out->size);
    if(!out->data) {
        *error=T(OUT_OF_MEMORY);
        return 0;
    }

    d3_copy(out->data,data+ship->page.start,prefix);
    pos=prefix;
    for(i=0;i<sound_copies;i++) {
        d3_copy(out->data+pos,sounds,sound_size);
        pos+=sound_size;
    }
    d3_copy(out->data+pos,data+sounds_end,laser->names_start-sounds_end);
    pos+=laser->names_start-sounds_end;
    for(i=0;i<GAM_GUNPOINTS;i++) {
        d3_copy(out->data+pos,projectile,name_size);
        pos+=name_size;
    }
    d3_copy(out->data+pos,data+laser->names_end,tail);

    battery=laser->offset-ship->page.start;
    d3_put32(out->data+1,out->size-1);
    d3_put_float(out->data+battery,energy);
    d3_put_float(out->data+battery+4,0);
    if(choice->quad_without_upgrade)
        for(i=0;i<count;i++)
            out->data[firing_mask(battery,i)]=(D3U8)quad;
    if(standard && standard->page.data) {
        const GamBattery *stock=&standard->batteries[0];
        const D3U8 *stock_data=standard->page.data;

        if(stock_data[stock->quad_mask]==quad && stock_data[stock->offset+GAM_MASK_COUNT]==count) {
            normal=0;
            for(i=0;i<count;i++)
                normal|=stock_data[firing_mask(stock->offset,i)];
            if(normal)
                for(i=0;i<count;i++)
                    out->data[firing_mask(battery,i)]=stock_data[firing_mask(stock->offset,i)];
        }
    }

    /* The normal primary battery launches the projectile without secondary controls. */
    flags=laser->quad_mask-ship->page.start-1;
    if(d3_u16(out->data+GAM_HEADER)>=6)
        out->data[flags--]&=(D3U8)~1; /* WBF_USER_TIMEOUT (0x100) */
    out->data[flags]&=(D3U8)~16; /* WBF_GUIDED */
    return 1;
}

int d3_build_weapon_mod(const D3Buffer *base,const D3Buffer *extra,const D3Buffer *original_extra,int restore_laser,
                        const D3ModChoice choices[D3_MOD_SHIPS],
                        float energy,D3Buffer *out,const char **error) {
    GamShip ships[D3_MOD_SHIPS],standard[D3_MOD_SHIPS];
    D3Buffer patched[D3_MOD_SHIPS];
    Reader table;
    GamPage page;
    D3U32 size=extra->size,pos=0;
    int i,changed=0,ok=0,stock_read=0;

    *error=0;
    d3_zero(out,sizeof(*out));
    d3_zero(ships,sizeof(ships));
    d3_zero(patched,sizeof(patched));
    if(!collect_mod_ships(base,ships,error) || !collect_mod_ships(extra,ships,error))
        return 0;

    for(i=0;i<D3_MOD_SHIPS;i++) {
        const GamShip *stock=0;
        int restore_masks=0,restore_sounds=0;
        float cost;

        int keep_laser=choices[i].weapon==-1;
        if(keep_laser && !(choices[i].salvos || choices[i].restore_salvos))
            continue;
        if(!ships[i].page.data) {
            *error=T(MOD_SHIP_MISSING);
            goto done;
        }
        if(!keep_laser && (choices[i].weapon<10 || choices[i].weapon>=D3_WEAPON_COUNT)) {
            *error=T(MOD_INVALID_WEAPON);
            goto done;
        }
        cost=choices[i].energy!=0?choices[i].energy:energy;
        if(!keep_laser && !valid_laser_energy(cost)) {
            *error=T(MOD_ENERGY_RANGE);
            goto done;
        }
        if(!keep_laser && restore_laser && original_extra && ships[i].page.data==extra->data) {
            D3ModChoice existing=read_mod_choice(&ships[i]);
            restore_masks=!choices[i].quad_without_upgrade && existing.quad_without_upgrade;
            restore_sounds=!choices[i].use_secondary_firing_sound && existing.use_secondary_firing_sound;
        }
        if(restore_masks || restore_sounds || choices[i].restore_salvos ||
           (choices[i].salvos && ships[i].page.data==extra->data)) {
            if(!stock_read) {
                d3_zero(standard,sizeof(standard));
                if(!collect_mod_ships(base,standard,error) || (original_extra && !collect_mod_ships(original_extra,standard,error)))
                    goto done;
                stock_read=1;
            }
            stock=&standard[i];
        }
        if(keep_laser) {
            patched[i].size=ships[i].page.end-ships[i].page.start;
            patched[i].data=d3_alloc(patched[i].size);
            if(!patched[i].data) { *error=T(OUT_OF_MEMORY); goto done; }
            d3_copy(patched[i].data,ships[i].page.data+ships[i].page.start,patched[i].size);
        } else if(!patch_gam_ship(&ships[i],restore_masks?stock:0,restore_sounds?stock:0,&choices[i],cost,&patched[i],error))
            goto done;
        if(!edit_patterns(&patched[i],&ships[i],stock,&choices[i])) {
            *error=T(MOD_PATTERN);
            goto done;
        }

        if(ships[i].page.data==extra->data)
            size-=ships[i].page.end-ships[i].page.start;
        size+=patched[i].size;
        changed=1;
    }

    if(!changed) {
        *error=T(MOD_NO_SHIPS);
        goto done;
    }

    out->data=d3_alloc(size);
    if(!out->data) {
        *error=T(OUT_OF_MEMORY);
        goto done;
    }

    /* Preserve the order and contents of every other overlay page. */
    table=reader(extra->data,extra->size,0);
    while(table.p<table.n) {
        if(!next_gam_page(&table,&page,error))
            goto done;

        for(i=0;i<D3_MOD_SHIPS;i++)
            if(patched[i].data && ships[i].page.data==extra->data && ships[i].page.start==page.start)
                break;

        if(i<D3_MOD_SHIPS) {
            d3_copy(out->data+pos,patched[i].data,patched[i].size);
            pos+=patched[i].size;
        } else {
            d3_copy(out->data+pos,page.data+page.start,page.end-page.start);
            pos+=page.end-page.start;
        }
    }

    for(i=0;i<D3_MOD_SHIPS;i++) {
        if(patched[i].data && ships[i].page.data!=extra->data) {
            d3_copy(out->data+pos,patched[i].data,patched[i].size);
            pos+=patched[i].size;
        }
    }
    out->size=size;
    ok=1;

done:
    for(i=0;i<D3_MOD_SHIPS;i++)
        d3_free(patched[i].data);
    if(!ok) {
        d3_free(out->data);
        d3_zero(out,sizeof(*out));
    }
    return ok;
}

int d3_number(const char *text,float *value){
    double n=0;
    int digits=0,point=0,negative=0,decimal_places=0,exponent=0;
    const char *p=text;
    while (*p==' ' || *p=='\t') p++;
    if (*p=='+' || *p=='-') { negative=*p=='-'; p++; }
    for (; *p && *p!=' ' && *p!='\t' && *p!='e' && *p!='E'; p++) {
        if (*p=='.' || *p==',') {
            if (point) return 0;
            point=1;
            continue;
        }
        if (*p<'0' || *p>'9' || ++digits>40) return 0;
        n=n*10+(*p-'0');
        decimal_places+=point;
    }
    if (*p=='e' || *p=='E') {
        int sign=1;
        p++;
        if (*p=='+' || *p=='-') { sign=*p=='-' ? -1 : 1; p++; }
        if (*p<'0' || *p>'9') return 0;
        while (*p>='0' && *p<='9') {
            exponent=exponent*10+(*p++-'0');
            if (exponent>100) return 0;
        }
        exponent*=sign;
    }
    while (*p==' ' || *p=='\t') p++;
    if (*p || !digits) return 0;
    exponent-=decimal_places;
    for (; exponent>0; exponent--) n*=10;
    for (; exponent<0; exponent++) n/=10;
    /* Nine-digit spellings of FLT_MAX can lie just above it. Reject at the midpoint to overflow. */
    if (n>=(double)FLT_MAX+0x1p103) return 0;
    if (n>FLT_MAX) n=FLT_MAX;
    *value=(float)(negative ? -n : n);
    return 1;
}
int d3_player_number(const char *text,int afterburner,float *value) {
    return d3_number(text,value) && *value>=0 && (!afterburner || *value<=1000000);
}

/* Only change the separator of a validated draft. Keep all typed digits. */
void d3_localize_number(char *text) {
    for (;*text;text++)
        if (*text=='.' || *text==',') *text=decimal_separator();
}

int d3_integer(const char *text,D3I32 minimum,D3I32 maximum,D3I32 *value){
    const char *p=text;int negative=0,digits=0;D3U32 n=0,limit;D3I32 v;
    while(*p==' ' || *p=='\t')p++;if(*p=='+' || *p=='-'){negative=*p=='-';p++;}limit=negative?2147483648u:2147483647u;
    while(*p>='0' && *p<='9'){if(n>(limit-(D3U32)(*p-'0'))/10)return 0;n=n*10+(D3U32)(*p++-'0');digits++;}
    while(*p==' ' || *p=='\t')p++;if(*p || !digits)return 0;v=negative?(D3I32)(0u-n):(D3I32)n;
    if(v<minimum || v>maximum)return 0;*value=v;return 1;
}
void d3_format_u32(char *dest,D3U32 n){char tmp[16];int count=0,i;do{tmp[count++]=(char)('0'+n%10);n/=10;}while(n);for(i=0;i<count;i++)dest[i]=tmp[count-i-1];dest[count]=0;}
void d3_format_i32(char *dest,D3I32 n){if(n<0){*dest++='-';d3_format_u32(dest,0u-(D3U32)n);}else d3_format_u32(dest,(D3U32)n);}
static void format_scientific(char *dest,double number) {
    D3U32 significand;
    int exponent=0;
    char digits[16];
    int i,last=8;
    while (number>=10) { number/=10; exponent++; }
    while (number>0 && number<1) { number*=10; exponent--; }
    significand=(D3U32)(number*1e8+0.5);
    if (significand==1000000000u) { significand/=10; exponent++; }
    d3_format_u32(digits,significand);
    while (last>0 && digits[last]=='0') last--;
    *dest++=digits[0];
    if (last>0) {
        *dest++=decimal_separator();
        for (i=1; i<=last; i++) *dest++=digits[i];
    }
    *dest++='E';
    *dest++=exponent<0 ? '-' : '+';
    d3_format_u32(dest,(D3U32)(exponent<0 ? -exponent : exponent));
}
void d3_format_float(char *dest,float f){
    D3U32 whole,fraction;char *p;int i;
    if(!d3_finite(f)){d3_string(dest,32,T(INVALID_FLOAT));return;}
    if(f<0){*dest++='-';f=-f;}
    if(f>1e9f){format_scientific(dest,f);return;}
    whole=(D3U32)f;fraction=(D3U32)(((double)f-whole)*1000+0.5);if(fraction==1000){whole++;fraction=0;}
    d3_format_u32(dest,whole);if(!fraction)return;p=dest+d3_length(dest);*p++=decimal_separator();
    for(i=100;i>=1;i/=10){*p++=(char)('0'+fraction/(D3U32)i);fraction%=(D3U32)i;}*p=0;while(p>dest && p[-1]=='0')*--p=0;
}

/* Keep ordinary values short, without rounding away small or precise edits. */
void d3_format_input(char *dest,float value) {
    float roundtrip;
    d3_format_float(dest,value);
    if (value>0 && d3_finite(value) && (!d3_number(dest,&roundtrip) || roundtrip!=value))
        format_scientific(dest,value);
}
