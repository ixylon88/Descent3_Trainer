/* SPDX-License-Identifier: GPL-3.0-or-later */
#include <stdio.h>
#include <float.h>
#include <stdlib.h>
#include <string.h>
#include <unistd.h>
#include <sys/stat.h>
#include "../src/d3core.h"
#include "../src/d3files.h"
#include "../src/d3text.h"
extern int d3_test_move_count,d3_test_fail_move_a,d3_test_fail_move_b;
static int assertions;
static void check(int ok,const char *message){if(!ok){fprintf(stderr,"FAIL: %s\n",message);exit(1);}assertions++;printf("PASS: %s\n",message);}
static D3Buffer read_file(const char *path){D3Buffer b;const char *error;if(!d3_read_file(path,&b,&error)){fprintf(stderr,"%s: %s\n",path,error);exit(1);}return b;}
static D3Game *parse(const D3Buffer *b){D3Game *g=d3_alloc(sizeof(*g));if(!d3_parse(g,b->data,b->size)){fprintf(stderr,"Parse: %s\n",g->error);exit(1);}return g;}
static void localization_test(void) {
    D3Game *game=d3_alloc(sizeof(*game));
    d3_set_language(D3_ENGLISH);
    check(!strcmp(T(WEAPON_CONCUSSION),"Concussion Missile") && !strcmp(T(COUNTERMEASURE_PROX_MINE),"Proximity Mine"),
          "English loadout names match the WPF editor");
    check(!d3_parse(game,0,0) && strstr(game->error,"Unsupported save size")==game->error,
          "English parser errors follow the interface language");
    d3_set_language(D3_GERMAN);
    check(!strcmp(T(WEAPON_CONCUSSION),"Ersch\xFCtterungsgescho\xDF") && !strcmp(T(COUNTERMEASURE_PROX_MINE),"Ann\xE4herungsmine"),
          "German loadout names match the WPF editor using ANSI bytes");
    check(!strcmp(T(OPEN),"\xD6" "ffnen...") && !strcmp(T(CLEAR_ALL),"Alle abw\xE4hlen") &&
          !strcmp(T(BOT_SUPPLIES),"Vorr\xE4te") && !strcmp(T(NO_COUNTERMEASURE),"Keine Gegenma\xDFnahme") &&
          !strcmp(T(CHECK_CHANGES),"\xC4nderungen pr\xFC" "fen"),
          "German interface captions use Windows-1252 umlauts and sharp S");
    check(!d3_parse(game,0,0) && strstr(game->error,"Keine unterst\xFCtzte Datei")==game->error,
          "German parser errors follow the interface language");
    const char *standard=T(COUNTERMEASURE_TAB);
    d3_set_language(D3_GERMAN_CH);
    check(!strcmp(T(COUNTERMEASURE_TAB),"Gegenmassnahmen") && !strcmp(T(MANAGER_CLOSE),"Schliessen") &&
          !strcmp(T(WEAPON_CONCUSSION),"Ersch\xFCtterungsgeschoss") &&
          strstr(T(MOD_EDIT_HINT),"\xABSchiff bearbeiten\xBB"),"Swiss captions, weapon names and quotation marks");
    check(strstr(T(FILE_SIZE),"Gr\xF6sse")!=0,"Swiss spelling in file size errors");
    int key;
    for (key=1;key<D3_TEXT_KEY_COUNT;key++) if (strchr(d3_text((D3Text)key),0xDF)) break;
    check(key==D3_TEXT_KEY_COUNT,"no Swiss resource contains a sharp S");
    const char filter[]="Spielst\xE4nde (saveg*)\0saveg*\0Alle Dateien\0*.*\0\0";
    check(!memcmp(T(OPEN_FILTER),filter,sizeof(filter)),"Swiss file filters retain all embedded NULs");
    d3_set_language(D3_GERMAN);
    check(!strcmp(standard,"Gegenma\xDFnahmen") && !strcmp(T(COUNTERMEASURE_TAB),standard),
          "switching languages preserves the original German captions");
    d3_free(game);
}
static void write_bytes(const char *p,const D3U8 *bytes,D3U32 n){FILE *f=fopen(p,"wb");if(!f || fwrite(bytes,1,n,f)!=n || fclose(f))exit(2);}
static void hash_hex(const D3U8 hash[32],char out[65]){int i;for(i=0;i<32;i++)sprintf(out+2*i,"%02x",hash[i]);out[64]=0;}
static void hash_test(void){
    D3U8 hash[32];char text[65];D3U8 *million=d3_alloc(1000000);
    d3_sha256((const D3U8*)"",0,hash);hash_hex(hash,text);check(!strcmp(text,"e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855"),"SHA-256 empty vector");
    d3_sha256((const D3U8*)"abc",3,hash);hash_hex(hash,text);check(!strcmp(text,"ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"),"SHA-256 abc vector");
    memset(million,'a',1000000);d3_sha256(million,1000000,hash);hash_hex(hash,text);check(!strcmp(text,"cdc76e5c9914fb9281a1c7e284d73e67f1809a48a497200e046d39ccc7112cd0"),"SHA-256 million-byte vector");d3_free(million);
}
static void set_options(D3Options *o){int i;o->energy=200;o->shields=200;o->afterburner=5;o->lives=99;o->score=123456;o->god=o->cloak=o->cooler=o->quad=o->reveal_map=1;o->converter=0;o->primary=9;o->secondary=19;for(i=0;i<20;i++){o->owned[i]=1;o->ammo[i]=(D3U16)(i<10?i*17:65535);}}
static void experimental_primary_test(const char *path) {
    const int smart=13;
    D3Buffer original=read_file(path),armed,saved,out;
    D3Game *game=parse(&original),*reopened;
    D3Options edit;

    d3_current(game,&edit);
    edit.owned[smart]=1;
    edit.ammo[smart]=6;
    check(d3_edit(game,&edit,&armed),"prepare owned Smart Missile with ammo");
    d3_free(game);
    game=parse(&armed);
    d3_current(game,&edit);
    edit.primary=smart;
    check(d3_edit(game,&edit,&saved),"select Smart Missile as primary");
    d3_put32(armed.data+game->player+216,smart);
    check(saved.size==armed.size && d3_equal(saved.data,armed.data,armed.size),
          "selecting Smart Missile as primary changes only the primary index");

    reopened=parse(&saved);
    d3_current(reopened,&edit);
    check(edit.primary==smart && d3_edit(reopened,&edit,&out) && out.size==saved.size &&
          d3_equal(out.data,saved.data,saved.size),"experimental primary reopens and survives a resave");
    d3_free(out.data);
    edit.owned[smart]=0;
    check(d3_edit(reopened,&edit,&out) && d3_u32(out.data+reopened->player+216)==0,
          "removing the experimental weapon restores an owned regular primary");
    d3_free(out.data);
    d3_put32(armed.data+game->player+216,20);
    check(!d3_parse(reopened,armed.data,armed.size),"flare index is rejected as an active primary");

    d3_free(reopened);
    d3_free(game);
    d3_free(saved.data);
    d3_free(armed.data);
    d3_free(original.data);
}

static void fixture(const char *path,const char *golden){
    D3Buffer b=read_file(path),out,again,off;D3Game *g=parse(&b),*edited,*disabled;D3Options o;int i;D3U8 *changed;
    check(g->player>0 && d3_string_equal(g->callsign,"Testpilot") && d3_string_equal(d3_ship(g),"Pyro-GL"),"historical player header and ship decoded");
    d3_current(g,&o);check(o.energy==100.125f && o.shields==87.25f && o.ammo[10]==4,"historical values match independent C++ generator");
    check(d3_edit(g,&o,&out) && out.size==b.size && d3_equal(out.data,b.data,b.size),"unchanged file is byte-identical");d3_free(out.data);
    o.unlock_black_pyro=1;
    check(!d3_edit(g,&o,&out),"Black Pyro unlock requires a saved definition");
    o.unlock_black_pyro=0;
    set_options(&o);check(d3_edit(g,&o,&out),"all requested edits accepted");edited=parse(&out);d3_current(edited,&o);
    check(o.energy==200 && o.shields==200 && o.afterburner==5 && o.lives==99 && o.score==123456,"player values changed");
    check(d3_god(edited) && d3_float(out.data+edited->player+116)==1e9f && d3_cloak(edited) && d3_float(out.data+edited->object.effect+12)==1e9f,"effect flags and long timers set");
    for(i=0;i<20;i++)check(o.owned[i] && o.ammo[i]==(D3U16)(i<10?i*17:65535),"weapon ownership and count");
    check(o.primary==9 && o.secondary==19,"active primary and secondary set");
    check(d3_has_item(edited,edited->cooler_id) && !d3_has_item(edited,edited->converter_id) && d3_has_item(edited,edited->quad_id) && d3_quad(edited),"equipment and Quad batteries agree");
    check((d3_u32(out.data+edited->object.battery+5*108+104)&16)!=0,"Super Laser Quad battery set");
    check((d3_u32(out.data+edited->player+168)&0x80100000u)==0x80100000u && d3_u32(out.data+edited->player+468)==7,"flare and unrelated raw fields preserved");
    for(i=0;i<(int)edited->map_count;i++)if(out.data[edited->map+i]!=1)break;check(i==(int)edited->map_count,"entire automap revealed");
    check(d3_equal(out.data+out.size-275,b.data+b.size-275,275),"opaque engine tail retained");
    check(d3_edit(edited,&o,&again) && again.size==out.size && d3_equal(again.data,out.data,out.size),"edited file unchanged round-trip");d3_free(again.data);
    if(golden){D3Buffer reference=read_file(golden);check(out.size==reference.size && d3_equal(out.data,reference.data,out.size),"native output exactly matches independently implemented C# editor");d3_free(reference.data);}
    o.god=o.cloak=o.cooler=o.quad=0;check(d3_edit(edited,&o,&off),"disable edits accepted");disabled=parse(&off);
    check(!d3_god(disabled) && !d3_cloak(disabled) && !d3_quad(disabled) && !d3_has_item(disabled,disabled->cooler_id),"effects and equipment disabled");
    changed=d3_alloc(b.size);d3_copy(changed,b.data,b.size);d3_put16(changed+32,3);check(!d3_parse(disabled,changed,b.size),"unknown version rejected");
    d3_copy(changed,b.data,b.size);d3_put16(changed+g->player-2,536);check(!d3_parse(disabled,changed,b.size),"modern 64-bit player ABI rejected");
    d3_copy(changed,b.data,b.size);d3_put16(changed+g->player+136,13);check(!d3_parse(disabled,changed,b.size),"object/player cross-link mismatch rejected");
    d3_copy(changed,b.data,b.size);d3_put32(changed+g->player+312,2);check(!d3_parse(disabled,changed,b.size),"inventory counts must agree");
    d3_copy(changed,b.data,b.size);changed[g->map]=2;check(!d3_parse(disabled,changed,b.size),"unknown map encoding rejected");
    check(!d3_parse(disabled,b.data,g->player+300),"truncated player rejected");
    d3_current(g,&o);o.owned[0]=0;check(!d3_edit(g,&o,&again),"last primary cannot be removed");
    d3_current(g,&o);o.energy=d3_float((const D3U8*)"\x00\x00\xc0\x7f");check(!d3_edit(g,&o,&again),"NaN inputs rejected");
    d3_copy(changed,b.data,b.size);d3_put32(changed+g->player+84,4097);d3_put_float(changed+g->player+116,12.5f);check(d3_parse(disabled,changed,b.size),"finite saved power-up accepted");
    d3_current(disabled,&o);check(d3_edit(disabled,&o,&again) && again.size==b.size && d3_equal(again.data,changed,b.size),"untouched finite power-up preserved");d3_free(again.data);
    d3_free(changed);d3_free(g);d3_free(edited);d3_free(disabled);d3_free(b.data);d3_free(out.data);d3_free(off.data);
}
static void integrity_tests(const char *dir,const char *work) {
    char path[512],dest[512];
    D3Buffer input,out,reference,removed;
    D3Game *g,*saved,*changed;
    D3Options edit,undo;
    D3U8 hash[32];
    D3WriteReport report;
    int i;
    snprintf(path,sizeof(path),"%s/fixture98-combined",dir);
    snprintf(dest,sizeof(dest),"%s/destination",work);
    input=read_file(path);
    g=parse(&input);
    d3_current(g,&edit);
    check(d3_edit(g,&edit,&out) && out.size==input.size && d3_equal(out.data,input.data,input.size),
          "combined fixture no-op preserves every byte");
    d3_free(out.data);
    edit.shields=123.5f;
    check(d3_edit(g,&edit,&out) && out.size==input.size && d3_float(out.data+8670)==123.5f &&
          d3_equal(out.data,input.data,8670) && d3_equal(out.data+8674,input.data+8674,input.size-8674),
          "only the four shield bytes can change");
    d3_free(out.data);
    for (i=0; i<2; i++) {
        snprintf(path,sizeof(path),"%s/fixture98-combined-%s",dir,i ? "mine" : "cargo");
        reference=read_file(path);
        d3_current(g,&edit);
        if (i) edit.countermeasure_counts[2]=1; else edit.cargo_counts[1]=1;
        check(d3_edit(g,&edit,&out) && out.size==input.size+(i ? 52 : 50) &&
              out.size==reference.size && d3_equal(out.data,reference.data,out.size),
              "single insertion matches independent bytes through EOF");
        saved=parse(&out);
        d3_current(saved,&undo);
        if (i) undo.countermeasure_counts[2]=0; else undo.cargo_counts[1]=0;
        check(d3_edit(saved,&undo,&removed) && removed.size==input.size && d3_equal(removed.data,input.data,input.size),
              "removal restores both streams and suffix");
        d3_free(saved); d3_free(out.data); d3_free(reference.data); d3_free(removed.data);
    }
    snprintf(path,sizeof(path),"%s/fixture98-combined-all",dir);
    reference=read_file(path);
    d3_current(g,&edit);
    edit.cloak=1;
    edit.cargo_counts[1]=edit.countermeasure_counts[2]=1;
    edit.guidebot_counts[0]=42;
    check(d3_edit(g,&edit,&out) && out.size==input.size+268 && out.size==reference.size &&
          d3_equal(out.data,reference.data,out.size),"four simultaneous edits match reference through EOF");
    saved=parse(&out);
    check(saved->player==12467 && saved->inventory.start==12967 && saved->countermeasures.start==13228 &&
          g->guidebot.offset==13376 && saved->guidebot.offset==13644,"independent positions after +166, +216 and +268");
    check(saved->inventory.count==4 && saved->inventory.selected==2 && !strcmp(saved->inventory.items[3].name,"GoWingNut") &&
          saved->countermeasures.count==4 && saved->countermeasures.selected==1 &&
          !strcmp(saved->countermeasures.items[3].name,"SeekerMine") && saved->guidebot.counts[0]==42,
          "items, counts and selections");

    snprintf(path,sizeof(path),"%s/fixture98-combined",dir);
    write_bytes(dest,input.data,input.size);
    d3_sha256(input.data,input.size,hash);
    {
        D3U32 offsets[]={saved->guidebot.offset+200,out.size-1,saved->guidebot.offset+8,
            saved->inventory.items[3].start+20,saved->countermeasures.items[3].start+12,
            saved->inventory.end-4,saved->player+171,saved->player+64};
        for (i=0; i<(int)(sizeof(offsets)/sizeof(offsets[0])); i++) {
            D3Buffer disk;
            out.data[offsets[i]]^=2;
            changed=parse(&out);
            check(!d3_verify_edit(g,&edit,changed),"detect unexpected value in a parseable output");
            check(!d3_write_file(dest,hash,dest,g,&edit,&out,&report) && report.error==T(EDIT_INTEGRITY),
                  "refuse changed preview before overwriting");
            check(!d3_write_file(path,hash,dest,g,&edit,&out,&report) && report.error==T(EDIT_INTEGRITY),
                  "refuse changed preview before saving a copy");
            disk=read_file(dest);
            check(disk.size==input.size && d3_equal(disk.data,input.data,input.size),"destination is untouched");
            d3_free(disk.data);
            d3_free(changed);
            out.data[offsets[i]]^=2;
        }
    }
    unlink(dest);
    d3_free(saved); d3_free(out.data); d3_free(reference.data); d3_free(g);

    d3_copy(input.data+246,"Chaff",5);
    g=parse(&input);
    d3_current(g,&edit);
    edit.countermeasure_counts[0]=4;
    check(!d3_edit(g,&edit,&out),"duplicate Chaff definitions cannot identify a target");
    d3_free(g);
    d3_copy(input.data+246,"Betty",5);
    d3_put32(input.data+13084+8,2);
    g=parse(&input);
    d3_current(g,&edit);
    edit.countermeasure_counts[0]=4;
    check(d3_supply_count(g,1,0)==D3_SUPPLY_AMBIGUOUS,"duplicate stacks are locked before the first edit");
    check(!d3_edit(g,&edit,&out),"ambiguous Chaff stack cannot be changed");
    d3_current(g,&edit);
    edit.active_countermeasure_weapon_id=2;
    check(!d3_edit(g,&edit,&out),"ambiguous Chaff stack cannot be selected");
    d3_current(g,&edit);
    edit.shields=123.5f;
    check(d3_edit(g,&edit,&out) && out.size==input.size && d3_equal(input.data+8674,out.data+8674,input.size-8674),
          "unrelated duplicate stacks are opaque");
    d3_free(out.data); d3_free(input.data); d3_free(g);
}

static void file_tests(const char *path,const char *dir){
    D3Buffer b=read_file(path),out,read;D3Game *g=parse(&b);D3Options o;D3U8 hash[32];char source[260],copy[260],target[260],backup[260];const char *error;D3WriteReport report;
    snprintf(source,260,"%s/saveg000",dir);snprintf(copy,260,"%s/copy",dir);snprintf(target,260,"%s/rollback",dir);
    write_bytes(source,b.data,b.size);d3_sha256(b.data,b.size,hash);d3_current(g,&o);o.energy=200;check(d3_edit(g,&o,&out),"prepare valid file output");
    check(d3_write_file(source,hash,copy,g,&o,&out,&report) && !report.backup[0],"copy write needs no existing destination");read=read_file(source);check(d3_equal(read.data,b.data,b.size),"copy preserves original file");d3_free(read.data);
    check(d3_write_file(source,hash,source,g,&o,&out,&report) && report.backup[0],"replacement creates timestamped backup");d3_string(backup,260,report.backup);read=read_file(backup);check(read.size==b.size && d3_equal(read.data,b.data,b.size),"backup contains exact original bytes");d3_free(read.data);
    check(!d3_write_file(source,hash,source,g,&o,&out,&report),"external changes prevent overwrite");
    write_bytes(target,b.data,b.size);d3_test_move_count=0;d3_test_fail_move_a=2;d3_test_fail_move_b=0;
    check(!d3_write_file(target,hash,target,g,&o,&out,&report) && !report.recovery[0],"failed replacement triggers successful rollback");read=read_file(target);check(read.size==b.size && d3_equal(read.data,b.data,b.size),"rollback restores exact original file");d3_free(read.data);
    d3_test_move_count=0;d3_test_fail_move_a=2;d3_test_fail_move_b=3;
    check(!d3_write_file(target,hash,target,g,&o,&out,&report) && report.recovery[0],"failed rollback reports original recovery backup");read=read_file(report.recovery);check(read.size==b.size && d3_equal(read.data,b.data,b.size),"original remains recoverable after both rename failures");d3_free(read.data);unlink(report.recovery);
    d3_test_fail_move_a=d3_test_fail_move_b=d3_test_move_count=0;
    {D3Buffer invalid;invalid.data=(D3U8*)"bad";invalid.size=3;check(!d3_write_file(source,hash,copy,g,&o,&invalid,&report),"invalid output rejected before file operations");}
    read=read_file(copy);check(read.size==out.size && d3_equal(read.data,out.data,out.size),"existing destination survives failed validation");d3_free(read.data);
    check(!d3_read_file("/this/file/does/not/exist",&read,&error),"missing file handled without writing");
    unlink(source);unlink(copy);unlink(backup);d3_free(g);d3_free(b.data);d3_free(out.data);
}
static void loadout_tests(const char *path){
    D3Buffer input=read_file(path),out,again;
    D3Game *original=parse(&input),*saved;
    D3Options edit;
    d3_current(original,&edit);
    check(d3_edit(original,&edit,&out) && out.size==input.size && d3_equal(out.data,input.data,input.size),"unchanged inventories stay byte-identical");
    d3_free(out.data);
    check(original->bot_status==D3_BOT_NO_DEFINITION && d3_supply_count(original,0,1)==0,
          "absent bot definition does not lock a defined Go Wingnut with zero stock");
    check(original->inventory.count==3 && original->countermeasures.count==3,"both inventory lists are decoded");
    check((d3_ship_permissions(original) & d3_ship_permission_bit(original,D3_BLACK_PYRO)) && !d3_prefers_black_pyro(original),
          "existing Black Pyro permission is visible");
    {
        D3Options ship_edit;
        D3Buffer unlocked,preferred;
        D3U32 permission_offset=original->player+468, original_permissions=d3_ship_permissions(original);
        d3_put32(input.data+permission_offset,0x40000009u);
        d3_current(original,&ship_edit);
        ship_edit.unlock_black_pyro=1;
        check(d3_edit(original,&ship_edit,&unlocked),"Black Pyro unlock accepted");
        saved=parse(&unlocked);
        check(d3_ship_permissions(saved)==0x4000000bu,"Black Pyro unlock retains other permissions");
        d3_current(saved,&ship_edit);
        ship_edit.prefer_black_pyro=1;
        check(d3_edit(saved,&ship_edit,&preferred),"Black Pyro briefing mode accepted");
        d3_free(saved);d3_free(unlocked.data);
        saved=parse(&preferred);
        check(d3_prefers_black_pyro(saved) && d3_ship_permissions(saved)==0x40000002u && !strcmp(d3_ship(saved),d3_ship(original)),
              "Black Pyro mode clears the other ship bits and preserves the active ship and unrelated bits");
        d3_current(saved,&ship_edit);
        check(d3_edit(saved,&ship_edit,&again) && again.size==preferred.size && d3_equal(again.data,preferred.data,preferred.size),
              "saved Black Pyro mode round-trips");
        d3_free(again.data);d3_free(saved);d3_free(preferred.data);
        d3_put32(input.data+permission_offset,original_permissions);
    }
    edit.cargo_counts[0]=4;
    edit.cargo_counts[1]=1;
    edit.countermeasure_counts[0]=8;
    edit.countermeasure_counts[1]=0;
    edit.countermeasure_counts[2]=12;
    edit.countermeasure_counts[3]=4;
    edit.countermeasure_counts[4]=5;
    edit.unlock_ships[1]=edit.unlock_ships[2]=1;
    check(d3_edit(original,&edit,&out),"loadout changes accepted");
    saved=parse(&out);
    check(saved->inventory.count==4 && saved->countermeasures.count==5,"both list counts and raw counts agree");
    check(!strcmp(d3_ship(saved),"Pyro-GL") && d3_ship_permissions(saved)==0x4000002bu,"ship bits use sparse table positions");
    check(saved->inventory.items[1].count==4 && !strcmp(saved->inventory.items[1].icon,"force.ogf") && saved->inventory.items[1].iflags==0x193,
          "original cargo flags and icon retained");
    check(saved->inventory.items[2].id==-1 && !strcmp(saved->inventory.items[2].name,"Mission cargo") && saved->inventory.selected==2,"selected mission entry preserved");
    check(saved->inventory.items[3].type==7 && saved->inventory.items[3].original_id==5 && saved->inventory.items[3].count==1,
          "new cargo entry has matching object IDs");
    check(saved->countermeasures.items[0].count==8 && !strcmp(saved->countermeasures.items[0].name,"Saved Chaff") &&
          !strcmp(saved->countermeasures.items[0].icon,"chaff.ogf") && saved->countermeasures.items[0].iflags==0x187,
          "existing countermeasure metadata survives a quantity change");
    check(saved->countermeasures.selected==0 && !strcmp(saved->countermeasures.items[1].name,"Custom countermeasure"),
          "removed selection falls back to a valid entry and custom entries survive");
    check(saved->countermeasures.items[2].id==5 && saved->countermeasures.items[2].original_type==7 && saved->countermeasures.items[2].original_id==8 &&
          saved->countermeasures.items[2].count==12 && saved->countermeasures.items[2].iflags==0x87,
          "new countermeasure records encode weapon and pickup IDs");
    check(saved->countermeasures.items[3].count==4 && saved->countermeasures.items[4].count==5,"Gunboy and Proximity Mine counts");
    check(out.size-saved->countermeasures.end==input.size-original->countermeasures.end &&
          d3_equal(out.data+saved->countermeasures.end,input.data+original->countermeasures.end,out.size-saved->countermeasures.end) &&
          d3_u32(out.data+saved->player+D3_PLAYER_SIZE)==0x1001,"opaque tail and guided projectile handle preserved");
    edit.active_countermeasure_weapon_id=original->countermeasure_ids[2];
    check(d3_edit(original,&edit,&again),"new countermeasure can be selected");
    {
        D3Game *selected=parse(&again);
        check(selected->countermeasures.items[selected->countermeasures.selected].id==edit.active_countermeasure_weapon_id,
              "selection targets the weapon ID after reindexing");
        d3_free(selected);d3_free(again.data);
    }
    edit.active_countermeasure_weapon_id=original->countermeasure_ids[1];
    check(!d3_edit(original,&edit,&again),"removed countermeasure cannot be selected");
    {
        D3Options cleared;
        D3Game *verified;
        int i;
        d3_current(original,&cleared);
        for (i=0; i<D3_COUNTERMEASURE_TYPES; i++) cleared.countermeasure_counts[i]=0;
        check(d3_edit(original,&cleared,&again),"all editable countermeasures can be cleared with a custom entry present");
        verified=parse(&again);
        check(verified->countermeasures.count==1 && verified->countermeasures.selected==0 &&
              verified->countermeasures.items[0].id==original->countermeasures.items[2].id,
              "clearing editable countermeasures preserves and selects the custom entry");
        d3_free(verified);
        d3_free(again.data);
    }
    edit.active_countermeasure_weapon_id=-1;
    edit.countermeasure_counts[3]=5;
    check(!d3_edit(original,&edit,&again),"Gunboy maximum enforced");
    d3_current(saved,&edit);
    check(d3_edit(saved,&edit,&again) && again.size==out.size && d3_equal(again.data,out.data,out.size),"edited file reopens and round-trips");
    d3_free(again.data);
    for(D3U32 i=0;i+sizeof("Seeker3Pack")<=input.size;i++) {
        if(!d3_equal(input.data+i,"Seeker3Pack",sizeof("Seeker3Pack"))) continue;
        d3_copy(input.data+i,"MissingPack",sizeof("MissingPack"));
        break;
    }
    check(d3_parse(original,input.data,input.size) && d3_supply_count(original,1,2)==D3_SUPPLY_NO_PICKUP,"no new entry when pickup definition is missing");
    d3_current(original,&edit);
    edit.countermeasure_counts[2]=1;
    check(!d3_edit(original,&edit,&again),"missing pickup ID is never guessed");
    for(D3U32 i=0;i+sizeof("Forcewall")<=input.size;i++) {
        if(!d3_equal(input.data+i,"Forcewall",sizeof("Forcewall"))) continue;
        d3_copy(input.data+i,"GoWingNut",sizeof("GoWingNut"));
        break;
    }
    check(d3_parse(original,input.data,input.size) && d3_supply_count(original,0,1)==D3_SUPPLY_AMBIGUOUS,
          "duplicate cargo definitions explain the locked Go Wingnut field");
    d3_current(original,&edit);
    check(d3_edit(original,&edit,&again) && again.size==input.size && d3_equal(again.data,input.data,input.size),
          "locked inventory entries remain byte-identical");
    d3_free(again.data);
    d3_free(original);d3_free(saved);d3_free(input.data);d3_free(out.data);
}
static void clear_loadout_test(const char *path) {
    D3Buffer bytes=read_file(path),out,again;
    D3Game *original=parse(&bytes),*saved;
    D3Options edit;
    int i;

    d3_current(original,&edit);
    check(edit.owned[10] && edit.ammo[10]>0 && original->countermeasures.count==2,
          "clear-all fixture starts with secondary ammo and standard countermeasures");
    for (i=10; i<20; i++) {
        edit.owned[i]=0;
        edit.ammo[i]=0;
    }
    for (i=0; i<D3_COUNTERMEASURE_TYPES; i++) edit.countermeasure_counts[i]=0;

    check(d3_edit(original,&edit,&out),"empty secondary and countermeasure loadouts can be saved");
    saved=parse(&out);
    d3_current(saved,&edit);
    for (i=10; i<20 && !edit.owned[i] && edit.ammo[i]==0; i++) {}
    check(i==20 && edit.secondary>=10 && edit.secondary<20,
          "no owned secondaries or ammo reopen with a valid secondary slot");
    check(saved->countermeasures.count==0 && saved->countermeasures.selected==0,
          "an empty countermeasure inventory reopens with the engine's default selection index");
    check(d3_edit(saved,&edit,&again) && again.size==out.size && d3_equal(again.data,out.data,out.size),
          "both empty loadouts survive an unchanged resave");

    d3_free(again.data);
    d3_free(saved);
    d3_free(out.data);
    d3_free(original);
    d3_free(bytes.data);
}
static void unique_target_tests(const D3Game *game) {
    D3Game *candidate=d3_alloc(sizeof(*candidate));
    D3Options edit;
    D3Buffer out;
    D3U32 start=game->object.start,tail=game->countermeasures.end;
    D3U32 size=game->size+(game->size-start);
    D3U8 *bytes=d3_alloc(size);

    d3_copy(bytes,game->data,game->size);
    d3_copy(bytes+game->size,game->data+start,game->size-start);
    check(!d3_parse(candidate,bytes,size) && !strcmp(candidate->error,T(AMBIGUOUS_PLAYER)),
          "two valid player sequences are ambiguous");
    d3_put16(bytes+game->player+136,13);
    check(d3_parse(candidate,bytes,size) && candidate->player==game->size+game->player-start,
          "a broken first player link leaves only the second sequence eligible");

    size=game->size+(game->size-tail);
    d3_copy(bytes,game->data,game->size);
    d3_copy(bytes+game->size,game->data+tail,game->size-tail);
    check(d3_parse(candidate,bytes,size) && !candidate->guidebot.offset && candidate->bot_status==D3_BOT_MULTIPLE,
          "two matching OSIRIS directories disable Guide-Bot editing");
    d3_current(candidate,&edit);
    edit.guidebot_counts[0]=42;
    check(!d3_edit(candidate,&edit,&out) && !out.data,
          "an ambiguous Guide-Bot edit is refused");
    d3_current(candidate,&edit);
    edit.shields=200;
    check(d3_edit(candidate,&edit,&out),"a shield edit is allowed with ambiguous script blocks");
    d3_put_float(bytes+game->object.shield,200);
    check(out.size==size && d3_equal(out.data,bytes,size),
          "a shield edit preserves both ambiguous script blocks");
    d3_free(out.data);

    d3_put32(bytes+game->guidebot.offset+44,0x1002);
    check(d3_parse(candidate,bytes,size) && candidate->guidebot.offset==game->size+game->guidebot.offset-tail,
          "only the second Guide-Bot record has the correct owner");
    d3_current(candidate,&edit);
    edit.guidebot_counts[0]=42;
    check(d3_edit(candidate,&edit,&out),"the unique Guide-Bot record is editable");
    bytes[game->size+game->guidebot.offset-tail+8]=42;
    check(out.size==size && d3_equal(out.data,bytes,size),
          "only the second Guide-Bot record is edited");
    d3_free(out.data);
    d3_free(bytes);
    d3_free(candidate);
}

static void guidebot_tests(const char *path) {
    D3Buffer bytes=read_file(path),out;
    D3Game *original=parse(&bytes),*saved;
    D3U32 body=original->guidebot.offset;
    D3Options edit;
    int i;
    check(body && !strcmp(original->guidebot.name,"Buddy") && original->guidebot.shields==20.0f &&
          original->guidebot.chatter && original->guidebot.counts[0]==3,"GuideBot memory and owning robot are decoded");
    check(original->bot_status==D3_BOT_AVAILABLE && d3_supply_count(original,0,1)==D3_SUPPLY_NO_DEFINITION,
          "Guide-Bot Wingnut supplies and the inventory definition are independent");
    unique_target_tests(original);
    d3_current(original,&edit);
    check(d3_edit(original,&edit,&out) && out.size==bytes.size && d3_equal(out.data,bytes.data,bytes.size),"untouched GuideBot is byte-identical");
    d3_free(out.data);
    D3Language previous=d3_language();
    d3_set_language(D3_GERMAN_CH);
    edit.rename_guidebot=1;d3_string(edit.guidebot_name,8,"Wei\xDF");
    check(d3_edit(original,&edit,&out) && !strcmp((const char *)out.data+body,"Wei\xDF"),
          "Swiss captions leave a sharp S in a user-supplied Guide-Bot name intact");
    d3_free(out.data);
    d3_set_language(previous);
    d3_string(edit.guidebot_name,8,"Buddy 2");
    edit.guidebot_chatter=0;
    for (i=0; i<D3_GUIDEBOT_POWERUPS; i++) edit.guidebot_counts[i]=D3_GUIDEBOT_MAX_COUNT;
    check(d3_edit(original,&edit,&out),"GuideBot name, chatter and supplies can be edited");
    saved=parse(&out);
    for (i=0; i<D3_GUIDEBOT_POWERUPS && saved->guidebot.counts[i]==D3_GUIDEBOT_MAX_COUNT; i++) {}
    check(!strcmp(saved->guidebot.name,"Buddy 2") && !saved->guidebot.chatter && i==D3_GUIDEBOT_POWERUPS,
          "GuideBot name, chatter and all maximum supply counts round-trip");
    d3_copy(bytes.data+body,"Buddy 2",8);
    for (i=0; i<D3_GUIDEBOT_POWERUPS; i++) bytes.data[body+8+i]=D3_GUIDEBOT_MAX_COUNT;
    d3_put32(bytes.data+body+96,0x28u);
    check(out.size==bytes.size && d3_equal(out.data,bytes.data,bytes.size),"GuideBot edit preserves the rest of the script state and the save");
    d3_free(saved);d3_free(out.data);
    edit.guidebot_counts[1]=128;
    check(!d3_edit(original,&edit,&out),"GuideBot signed-byte supply limit is enforced");
    d3_put32(bytes.data+body+44,0x1002u);
    check(d3_parse(original,bytes.data,bytes.size) && !original->guidebot.offset && original->bot_status==D3_BOT_UNVERIFIED && !d3_edit(original,&edit,&out),
          "a GuideBot chunk owned by another player is not editable");
    for(D3U32 k=0;k+sizeof("OSIRIS")<=bytes.size;k++) {
        if(d3_equal(bytes.data+k,"OSIRIS",sizeof("OSIRIS"))) { bytes.data[k]=0; break; }
    }
    check(d3_parse(original,bytes.data,bytes.size) && original->bot_status==D3_BOT_NO_SCRIPT &&
          !original->guidebot.offset,"an unrecognized script directory has a distinct explanation");
    d3_free(original);d3_free(bytes.data);
}
static D3Buffer make_table(void){
    D3Buffer b;D3U32 p=5;int i,j;b.data=d3_alloc(8192);b.data[0]=6;d3_put16(b.data+p,6);p+=2;d3_copy(b.data+p,"Pyro-GL",8);p+=8;for(i=0;i<6;i++)b.data[p++]=0;p+=8+68+12;
    for(i=0;i<21;i++){b.data[p++]=0;for(j=0;j<3;j++)b.data[p++]=0;d3_put32(b.data+p,(D3U32)(i*7));p+=4+211;for(j=0;j<16;j++)b.data[p++]=0;}
    d3_put32(b.data+1,p-1);b.size=p;return b;
}
static void table_tests(const char *dir){
    D3Buffer table=make_table(),hog;D3U16 caps[21];int found=0;const char *error;char path[260];
    check(d3_limits_table(table.data,table.size,"pyro-gl",caps,&found,&error) && found && caps[10]==70 && caps[19]==133,"ship limits decoded by saved ship name");
    snprintf(path,260,"%s/Table.gam",dir);write_bytes(path,table.data,table.size);check(d3_load_limits_file(path,"Pyro-GL",caps,&error) && caps[19]==133,"plain ship-table file loaded");unlink(path);
    hog.size=116+table.size;hog.data=d3_alloc(hog.size);d3_copy(hog.data,"HOG2",4);d3_put32(hog.data+4,1);d3_put32(hog.data+8,116);d3_copy(hog.data+68,"Table.gam",10);d3_put32(hog.data+108,table.size);d3_copy(hog.data+116,table.data,table.size);
    snprintf(path,260,"%s/test.hog",dir);write_bytes(path,hog.data,hog.size);check(d3_load_limits_file(path,"Pyro-GL",caps,&error) && caps[10]==70,"HOG2 archive table loaded by offsets");
    d3_put32(hog.data+108,0x7fffffffu);write_bytes(path,hog.data,hog.size);check(!d3_load_limits_file(path,"Pyro-GL",caps,&error),"archive entry outside file rejected");unlink(path);
    d3_put32(table.data+1,0x7fffffffu);check(!d3_limits_table(table.data,table.size,"Pyro-GL",caps,&found,&error),"table length outside file rejected");d3_free(table.data);d3_free(hog.data);
}
static D3U32 mod_laser_offset(const char *ship) {
    return 5+2+(D3U32)strlen(ship)+1+6+88+8;
}

static D3Buffer make_mod_page(int version,const char *ship,const char *prefix,int normal,int quad,int has_laser_sound) {
    D3Buffer page={d3_alloc(12000),0};
    D3U32 p=5,laser;
    int slot,i;
    char projectile[32],sound[64];

    page.data[0]=6;
    d3_put16(page.data+p,(D3U16)version);
    p+=2;
    strcpy((char*)page.data+p,ship);
    p+=(D3U32)strlen(ship)+1+6+88;

    for(slot=0;slot<21;slot++) {
        p+=4; /* Fire flags and three empty names. */
        d3_put32(page.data+p,(D3U32)(slot*7));
        p+=4;
        laser=p;
        d3_put_float(page.data+p,3);
        d3_put_float(page.data+p+4,slot>=10?1:0);
        p+=24;

        for(i=0;i<8;i++) {
            page.data[p++]=(D3U8)(slot==0?normal:(i==1?0x40:0));
            d3_put_float(page.data+p,0.5f);
            p+=20;
        }
        page.data[p++]=2;
        p+=15;
        page.data[p++]=16;
        if(version==6)
            page.data[p++]=1;
        page.data[p++]=(D3U8)(slot==0?quad:0);
        if(p-laser!=(D3U32)(version>=6?211:210))exit(2);
        snprintf(sound,sizeof(sound),"%sLaunch%d",prefix,slot);
        for(i=0;i<8;i++) {
            const char *name="";
            if(slot==0 && has_laser_sound && i<2)name=i==0?"TemplateLaserA":"TemplateLaserB";
            if(slot!=0 && i==0)name="InactiveSecondary";
            if(slot!=0 && slot!=14 && i==1)name=sound;
            if(i==2)name="UnusedPatternSound";
            strcpy((char*)page.data+p,name);
            p+=(D3U32)strlen(name)+1;
        }

        snprintf(projectile,sizeof(projectile),"%s%d",prefix,slot);
        for(i=0;i<8;i++) {
            const char *name=i==6?projectile:"Unused";
            strcpy((char*)page.data+p,name);
            p+=(D3U32)strlen(name)+1;
        }
    }

    d3_put32(page.data+1,p-1);
    page.size=p;
    return page;
}

static D3U32 skip_mod_names(const D3U8 *data,D3U32 pos,int count) {
    int i;
    for(i=0;i<count;i++)
        pos+=(D3U32)strlen((const char*)data+pos)+1;
    return pos;
}

static int mod_sounds_match(const D3U8 *data,D3U32 pos,const char *first,const char *second) {
    return !strcmp((const char*)data+pos,first) && !strcmp((const char*)data+skip_mod_names(data,pos,1),second) &&
           !strcmp((const char*)data+skip_mod_names(data,pos,2),"UnusedPatternSound");
}

static void weapon_mod_file_test(const char *dir,const D3Buffer *table,const D3Buffer *extra,
                                 const D3ModChoice choices[D3_MOD_SHIPS],const D3Buffer *expected) {
    D3Buffer archive={d3_alloc(116+extra->size),116+extra->size},output,read,previous;
    D3WriteReport report;
    D3ModChoice edit[D3_MOD_SHIPS]={{.weapon=-1},{.weapon=-1},{.weapon=-1},{.weapon=-1}},reopened[D3_MOD_SHIPS];
    D3ModInfo sounds[D3_MOD_SHIPS];
    char source[260],hog[260],destination[260],found[260],game_archive[260];
    const char *error;
    D3U32 pos;

    snprintf(source,sizeof(source),"%s/Table.gam",dir);
    snprintf(hog,sizeof(hog),"%s/extra13.hog",dir);
    snprintf(destination,sizeof(destination),"%s/extra.gam",dir);

    d3_copy(archive.data,"HOG2",4);
    d3_put32(archive.data+4,1);
    d3_put32(archive.data+8,116);
    d3_copy(archive.data+68,"extra.gam",10);
    d3_put32(archive.data+108,extra->size);
    d3_copy(archive.data+116,extra->data,extra->size);

    snprintf(game_archive,sizeof(game_archive),"%s/d3.hog",dir);
    check(!d3_mod_game_data_path(dir,found) && !found[0],"a folder without d3.hog clears game data");
    write_bytes(game_archive,archive.data,archive.size);
    check(d3_mod_game_data_path(dir,found) && !strcmp(found,game_archive),"game folder resolves its d3.hog");
    check(unlink(game_archive)==0,"temporary game archive removed");

    write_bytes(source,table->data,table->size);
    write_bytes(hog,archive.data,archive.size);
    check(d3_mod_destination(source,found) && !strcmp(found,destination) &&
          d3_find_mod_template(source,found,&error) && !strcmp(found,hog),
          "the original game's destination is beside its game data and the template is discovered in the archive");
    check(d3_read_mod_file(source,hog,reopened,sounds,&error) &&
          reopened[0].weapon==-1 && reopened[3].weapon==-1 &&
          !strcmp(sounds[0].names[3],"Stock0-Launch13") && !strcmp(sounds[3].names[3],"OverlayLaunch13") &&
          !sounds[3].names[4][0],
          "sound previews use the effective ship pages and omit unnamed active sounds");
    check(d3_load_weapon_mod(source,0,choices,21,&output,&error) &&
          output.size==expected->size && d3_equal(output.data,expected->data,expected->size),
          "mod export discovers the existing extra.gam inside the installed HOG");
    check(d3_write_mod_file(destination,&output,&error),"new mod table is exported");
    check(!d3_write_mod_file(destination,&archive,&error),"existing mod output cannot be overwritten");
    read=read_file(destination);
    check(read.size==expected->size && d3_equal(read.data,expected->data,expected->size),"exported mod matches the generated table");
    d3_free(read.data);
    d3_free(output.data);
    d3_free(archive.data);
    unlink(destination);

    edit[0].weapon=13;
    edit[0].quad_without_upgrade=1;
    edit[0].use_secondary_firing_sound=1;
    check(d3_install_weapon_mod(source,0,edit,35,&report) && !report.backup[0],
          "first install writes the file directly to the game folder");
    previous=read_file(destination);
    check(d3_find_mod_template(source,found,&error) && !strcmp(found,destination) &&
          d3_read_mod_file(0,found,reopened,0,&error) && reopened[0].weapon==13 &&
          reopened[0].energy==35 && reopened[0].quad_without_upgrade && reopened[0].use_secondary_firing_sound &&
          !reopened[0].can_enable_secondary_firing_sound && reopened[1].weapon==-1,
          "reopening the installed mod restores its projectile, energy, Quad mode and firing sound option");
    check(d3_load_weapon_mod(source,0,reopened,35,&output,&error) && output.size==previous.size &&
          d3_equal(output.data,previous.data,previous.size),"exporting the reopened mod preserves the installed bytes");
    d3_free(output.data);

    edit[0].quad_without_upgrade=0;
    edit[0].use_secondary_firing_sound=0;
    edit[1].weapon=14;
    edit[1].energy=9;
    d3_test_move_count=0;
    d3_test_fail_move_a=2;
    check(!d3_install_weapon_mod(source,0,edit,24,&report) && !report.recovery[0],
          "failed mod replacement rolls back the active file");
    d3_test_fail_move_a=0;
    read=read_file(destination);
    check(read.size==previous.size && d3_equal(read.data,previous.data,read.size),
          "rollback restores the previous extra.gam exactly");
    d3_free(read.data);

    check(d3_install_weapon_mod(source,0,edit,24,&report) && report.backup[0],
          "reinstall replaces extra.gam with a backup");
    read=read_file(report.backup);
    check(read.size==previous.size && d3_equal(read.data,previous.data,read.size),
          "the mod backup contains the exact previously installed configuration");
    d3_free(read.data);
    d3_free(previous.data);
    check(d3_read_mod_file(0,destination,reopened,0,&error) && reopened[0].weapon==13 &&
          reopened[0].energy==24 && !reopened[0].quad_without_upgrade &&
          reopened[1].weapon==14 && reopened[1].energy==9,
          "changing a mod reloads the normal mode and preserves individual energy costs");
    read=read_file(destination);
    for(pos=0;pos<read.size;pos+=d3_u32(read.data+pos+1)+1)
        if(read.data[pos]==6 && !strcmp((const char*)read.data+pos+7,d3_mod_ship_name(0)))
            break;
    check(pos<read.size && read.data[pos+mod_laser_offset(d3_mod_ship_name(0))+24]==3,
          "updating the installed mod restores the stock Laser firing mask");
    check(!reopened[0].use_secondary_firing_sound && reopened[0].can_enable_secondary_firing_sound &&
          mod_sounds_match(read.data,pos+mod_laser_offset(d3_mod_ship_name(0))+211,"TemplateLaserA","TemplateLaserB"),
          "disabling the firing sound option restores the stock Laser pattern sounds");
    d3_free(read.data);

    unlink(report.backup);
    unlink(destination);
    unlink(hog);
    unlink(source);
}

static D3Buffer salvo_fixture(const char *dir,const char *name) {
    char path[512];
    snprintf(path,sizeof(path),"%s/salvos-%s.gam",dir,name);
    return read_file(path);
}

static void set_salvo_costs(D3ModChoice choices[D3_MOD_SHIPS]) {
    choices[0].cost_mask|=D3_TRIPLE_NAPALM;
    choices[0].salvo_costs[6]=3;
    choices[1].cost_mask|=D3_TRIPLE_NAPALM;
    choices[1].salvo_costs[6]=0;
    choices[3].cost_mask|=D3_TRIPLE_NAPALM;
    choices[3].salvo_costs[6]=6;
    choices[0].cost_mask|=D3_TRIPLE_OMEGA|D3_PAIR_HOMING|D3_PAIR_FRAG;
    choices[0].salvo_costs[0]=.125f;
    choices[0].salvo_costs[1]=1;
    choices[0].salvo_costs[3]=0;
    choices[1].cost_mask|=D3_TRIPLE_OMEGA;
    choices[1].salvo_costs[0]=0;
    choices[2].cost_mask|=D3_PAIR_HOMING|D3_MAGNUM_FOUR;
    choices[2].salvo_costs[1]=3;
    choices[2].salvo_costs[5]=1;
    choices[3].cost_mask|=D3_PAIR_FRAG;
    choices[3].salvo_costs[3]=5;
}

static void primary_tests(const char *dir) {
    D3Buffer base=salvo_fixture(dir,"primary-base"),out,ref,again;
    D3ModInfo info[D3_MOD_SHIPS];
    D3ModChoice choices[D3_MOD_SHIPS],loaded[D3_MOD_SHIPS];
    const char *error;
    const int extras[]={D3_TRIPLE_FUSION|D3_DOUBLE_VAUSS|D3_MAGNUM_SUPER|D3_BLACK_PLASMA,
        D3_TRIPLE_FUSION|D3_MAGNUM_SUPER|D3_BLACK_PLASMA,D3_BLACK_PLASMA,
        D3_TRIPLE_FUSION|D3_DOUBLE_VAUSS|D3_MAGNUM_SUPER};
    int donor,i;
    float cost;
    for(donor=0;donor<=4;donor++) {
        char name[32];
        if(donor==4) strcpy(name,"primary-all");else snprintf(name,sizeof(name),"primary-%d",donor);
        ref=salvo_fixture(dir,name);
        check(d3_read_mod_configuration(&base,&base,0,choices,info,&error),"inspect stock primary cycles");
        for(i=0;i<4;i++) {
            int selected=donor==4 ? (i+1)%4 : donor;
            check((info[i].available & D3_MICROWAVES)==(D3_MICROWAVES ^ (D3_PYRO_MICROWAVE<<i)) &&
                  (info[i].built_in & D3_MICROWAVES)==(D3_PYRO_MICROWAVE<<i) && !choices[i].salvos,
                  "each ship keeps its own Microwave cycle and offers three alternatives");
            if(selected!=i) choices[i].salvos=D3_PYRO_MICROWAVE<<selected;
            if(donor==4) choices[i].salvos|=extras[i];
        }
        check((info[2].built_in & (D3_TRIPLE_FUSION|D3_MAGNUM_SUPER))==(D3_TRIPLE_FUSION|D3_MAGNUM_SUPER),
              "Magnum already has triple Fusion and alternating Super Lasers");
        check(d3_build_weapon_mod(&base,&base,0,0,choices,0,&out,&error) &&
              out.size==ref.size && d3_equal(out.data,ref.data,ref.size),"match all reference steps, waits, sounds and Quad masks");
        check(d3_read_mod_configuration(&base,&out,0,loaded,info,&error),"read primary choices back");
        for(i=0;i<4;i++) check(choices[i].salvos==loaded[i].salvos,"reopened cycles match the selected ship");
        check(d3_build_weapon_mod(&base,&out,0,0,loaded,0,&again,&error) &&
              again.size==out.size && d3_equal(again.data,out.data,out.size),"primary re-export is identical");
        d3_free(again.data);
        for(i=0;i<4;i++) {loaded[i].restore_salvos=loaded[i].salvos;loaded[i].salvos=0;}
        check(d3_build_weapon_mod(&base,&out,0,0,loaded,0,&again,&error) &&
              again.size==base.size && d3_equal(again.data,base.data,base.size),"restore even the unused patterns and sounds");
        d3_free(again.data);
        if(donor==1) {
            D3Buffer other=salvo_fixture(dir,"primary-2");
            for(i=0;i<4;i++) if(i!=2) loaded[i].salvos=D3_MAGNUM_MICROWAVE;
            check(d3_build_weapon_mod(&base,&out,0,0,loaded,0,&again,&error) &&
                  again.size==other.size && d3_equal(again.data,other.data,other.size),"switch four single steps to two then one");
            d3_free(again.data);d3_free(other.data);
        }
        d3_free(out.data);d3_free(ref.data);
    }
    ref=salvo_fixture(dir,"primary-custom");
    check(d3_read_mod_configuration(&base,&ref,0,choices,info,&error) &&
          !(info[0].available & D3_PHOENIX_MICROWAVE) && (info[0].available & D3_BLACK_MICROWAVE) &&
          !(info[3].available & D3_PHOENIX_MICROWAVE) && !(info[0].available & D3_TRIPLE_FUSION),
          "reject incompatible projectiles, custom sounds and restricted flags");
    choices[0].salvos=D3_PHOENIX_MICROWAVE;
    check(!d3_build_weapon_mod(&base,&ref,0,0,choices,0,&out,&error),"reject forced incompatible Microwave");
    choices[0].salvos=D3_MAGNUM_MICROWAVE|D3_PHOENIX_MICROWAVE;
    check(!d3_build_weapon_mod(&base,&base,0,0,choices,0,&out,&error),"reject conflicting Microwave cycles");
    check(d3_parse_salvo_cost(D3_MAGNUM_MICROWAVE,"0,125",&cost) && cost==.125f &&
          !d3_parse_salvo_cost(D3_DOUBLE_VAUSS,"0.5",&cost),"fractional energy but whole Vauss ammo");
    d3_free(ref.data);d3_free(base.data);
}

static void mod_energy_tests(const char *dir) {
    D3Buffer base=salvo_fixture(dir,"base"),out,again,previous={0};
    D3ModChoice choices[D3_MOD_SHIPS],loaded[D3_MOD_SHIPS];
    D3ModInfo info[D3_MOD_SHIPS];
    const char *error,*invalid[]={"","0,0.1","1..0","-1","NaN","Infinity","1e50"};
    D3Language previous_language=d3_language();
    int i;
    float laser,omega,ammo;
    char formatted[48];
    check(d3_read_mod_configuration(&base,&base,0,choices,info,&error),"load energy test template");
    for (i=0;i<2;i++) {
        const char *input=i ? "0,01" : "0.01";
        d3_set_language(i ? D3_ENGLISH : D3_GERMAN);
        check(d3_parse_laser_energy(input,&laser) && laser==.01f &&
              d3_parse_salvo_cost(D3_TRIPLE_OMEGA,input,&omega) && omega==.01f &&
              !d3_parse_salvo_cost(D3_DOUBLE_VAUSS,input,&ammo),"accept hundredths for energy only");
        choices[0].weapon=11;
        choices[0].use_secondary_firing_sound=1;
        choices[0].salvos=choices[0].cost_mask=D3_TRIPLE_OMEGA;
        choices[0].salvo_costs[0]=omega;
        check(d3_build_weapon_mod(&base,&base,0,0,choices,laser,&out,&error) &&
              d3_read_mod_configuration(&base,&out,0,loaded,info,&error) &&
              loaded[0].energy==.01f && loaded[0].salvo_costs[0]==.01f,"reopen both costs at 0.01");
        d3_format_input(formatted,loaded[0].energy);
        check(!strcmp(formatted,i ? "0.01" : "0,01") &&
              d3_parse_laser_energy(formatted,&laser) && laser==.01f,"display hundredths in the selected language");
        check(d3_build_weapon_mod(&base,&out,0,0,loaded,0,&again,&error) && again.size==out.size &&
              d3_equal(again.data,out.data,out.size),"re-export hundredths byte for byte");
        d3_free(again.data);
        if (i) {
            check(previous.size==out.size && d3_equal(previous.data,out.data,out.size),
                  "both separators produce identical GAM bytes");
            d3_free(previous.data);
        }
        previous=out;
    }
    d3_free(previous.data);
    for (i=0;i<(int)(sizeof(invalid)/sizeof(*invalid));i++)
        check(!d3_parse_laser_energy(invalid[i],&laser) &&
              !d3_parse_salvo_cost(D3_TRIPLE_OMEGA,invalid[i],&omega),"reject invalid energy");
    check(!d3_parse_laser_energy("0",&laser) && !d3_parse_laser_energy("2e38",&laser) &&
          d3_parse_salvo_cost(D3_TRIPLE_OMEGA,"0",&omega),"only Laser energy must be positive and safe to double");
    d3_set_language(D3_GERMAN_CH);
    d3_format_input(formatted,.01f);
    check(!strcmp(formatted,"0.01") && !strcmp(T(ENERGY),"Energie") &&
          d3_parse_laser_energy("0,01",&laser) && laser==.01f,"Swiss German uses German captions and a decimal point");
    d3_set_language(previous_language);
    d3_free(base.data);
}

static void salvo_tests(const char *dir) {
    const char *cases[]={"omega","pairs","four","napalm","all","laser","costs","laser-costs"};
    const int pair=D3_PAIR_HOMING|D3_PAIR_CONCUSSION|D3_PAIR_FRAG|D3_PAIR_NAPALM;
    const int four=D3_MAGNUM_FOUR|D3_FOUR_HOMING|D3_FOUR_FRAG|D3_FOUR_NAPALM;
    const int magnum=pair|four|D3_TRIPLE_OMEGA;
    const int every=(1<<D3_SALVO_COUNT)-1;
    const int modes[]={D3_TRIPLE_OMEGA,pair,D3_MAGNUM_FOUR,D3_TRIPLE_NAPALM,every,every,every,every};
    const int all[]={pair|D3_TRIPLE_OMEGA|D3_TRIPLE_NAPALM,pair|D3_TRIPLE_OMEGA|D3_TRIPLE_NAPALM,
        D3_TRIPLE_OMEGA|D3_PAIR_HOMING|D3_PAIR_FRAG|D3_PAIR_NAPALM|D3_MAGNUM_FOUR,D3_TRIPLE_NAPALM|D3_PAIR_FRAG|D3_PAIR_NAPALM};
    D3Buffer base=salvo_fixture(dir,"base"),invalid=salvo_fixture(dir,"incompatible"),custom=salvo_fixture(dir,"custom");
    D3Buffer out,again,ref;
    D3ModInfo info[D3_MOD_SHIPS];
    D3ModChoice choices[D3_MOD_SHIPS],loaded[D3_MOD_SHIPS];
    const char *error;
    int i,j,mode;

    check(d3_read_mod_configuration(&base,&base,0,choices,info,&error),"preview salvo options");
    for(i=0;i<D3_MOD_SHIPS;i++)
        check(choices[i].weapon==-1 && !choices[i].salvos && info[i].available==(i==2 ? magnum : all[i]),"detect available patterns per ship");
    check(info[2].built_in==D3_TRIPLE_NAPALM && choices[2].salvo_costs[6]==9 && choices[0].salvo_costs[6]==9,
          "Magnum supplies the built-in triple spray and the suggested cost");
    check(info[3].built_in==(D3_TRIPLE_OMEGA|D3_PAIR_HOMING|D3_PAIR_CONCUSSION),"Black Pyro has three built-in options");
    for(j=0;j<(int)(sizeof(cases)/sizeof(cases[0]));j++) {
        int laser=!strncmp(cases[j],"laser",5);
        if(strstr(cases[j],"costs")) set_salvo_costs(choices);
        for(i=0;i<D3_MOD_SHIPS;i++) {
            choices[i].weapon=laser ? 11 : -1;
            choices[i].quad_without_upgrade=choices[i].use_secondary_firing_sound=laser;
            choices[i].salvos=(i==2 && modes[j]==pair ? magnum : all[i]) & modes[j];
        }
        ref=salvo_fixture(dir,cases[j]);
        check(d3_build_weapon_mod(&base,&base,0,0,choices,laser ? 23 : 0,&out,&error) &&
              out.size==ref.size && d3_equal(out.data,ref.data,out.size),"salvos match the shared reference including sounds and timing");
        check(d3_read_mod_configuration(&base,&out,0,loaded,info,&error),"reopen salvo export");
        for(i=0;i<D3_MOD_SHIPS;i++) check(loaded[i].salvos==choices[i].salvos,"reopen the selected options");
        check(d3_build_weapon_mod(&base,&out,0,0,loaded,0,&again,&error) && again.size==out.size &&
              d3_equal(again.data,out.data,out.size),"salvo re-export is byte-identical");
        d3_free(again.data);
        if(!strcmp(cases[j],"costs")) {
            D3Buffer adjusted=salvo_fixture(dir,"adjusted");
            check(loaded[0].salvo_costs[6]==3 && loaded[1].salvo_costs[6]==0 && loaded[3].salvo_costs[6]==6 &&
                  loaded[3].salvo_costs[4]==2,"primary Napalm costs are independent of Napalm Rocket pairs");
            check(loaded[0].salvo_costs[0]==.125f && loaded[0].salvo_costs[3]==0 &&
                  loaded[1].salvo_costs[0]==0 && loaded[2].salvo_costs[1]==3 &&
                  loaded[2].salvo_costs[5]==1 && loaded[3].salvo_costs[3]==5,
                  "free, fractional and ship-specific costs reopen independently");
            loaded[0].salvo_costs[0]=.00125f;
            loaded[2].salvo_costs[5]=3;
            check(d3_build_weapon_mod(&base,&out,0,0,loaded,0,&again,&error) && again.size==adjusted.size &&
                  d3_equal(again.data,adjusted.data,adjusted.size),"editing only costs keeps all firing sounds and steps intact");
            d3_free(again.data);d3_free(adjusted.data);
        }
        if(!laser) {
            for(i=0;i<D3_MOD_SHIPS;i++) {
                loaded[i].restore_salvos=loaded[i].salvos;
                loaded[i].salvos=0;
            }
            check(d3_build_weapon_mod(&base,&out,0,0,loaded,0,&again,&error) && again.size==base.size &&
                  d3_equal(again.data,base.data,base.size),"reset restores the complete original template");
            d3_free(again.data);
        }
        d3_free(ref.data);d3_free(out.data);
    }
    {
        const char *width_cases[]={"magnum-pairs","fours","laser-fours","four-costs"};
        D3Buffer missing=salvo_fixture(dir,"no-points");
        check(d3_read_mod_configuration(&base,&missing,0,choices,info,&error) && !(info[2].available & four) &&
              choices[2].salvos==D3_PAIR_HOMING,"four-shot options require all four points even with an imported pair");
        choices[2]=(D3ModChoice){.weapon=-1,.salvos=D3_FOUR_HOMING,.restore_salvos=D3_PAIR_HOMING};
        check(!d3_build_weapon_mod(&base,&missing,0,0,choices,0,&out,&error),"no width switch without all four points");
        d3_free(missing.data);
        for(j=0;j<4;j++) {
            int laser=!strcmp(width_cases[j],"laser-fours");
            int requested=j==0 ? pair : four;
            choices[2]=(D3ModChoice){.weapon=laser ? 11 : -1,.quad_without_upgrade=laser,
                                     .use_secondary_firing_sound=laser,.salvos=requested};
            if(j==3) {
                choices[2].cost_mask=four;
                choices[2].salvo_costs[5]=0;
                choices[2].salvo_costs[7]=1;
                choices[2].salvo_costs[8]=3;
                choices[2].salvo_costs[9]=5;
            }
            ref=salvo_fixture(dir,width_cases[j]);
            check(d3_build_weapon_mod(&base,&base,0,0,choices,laser ? 23 : 0,&out,&error) &&
                  out.size==ref.size && d3_equal(out.data,ref.data,out.size),"Magnum matches the full reference including point names");
            d3_free(ref.data);
            check(d3_read_mod_configuration(&base,&out,0,loaded,info,&error) && loaded[2].salvos==requested &&
                  info[2].available==magnum,"Magnum reopens with all alternate widths");
            if(j==3) check(loaded[2].salvo_costs[5]==0 && loaded[2].salvo_costs[7]==1 &&
                          loaded[2].salvo_costs[8]==3 && loaded[2].salvo_costs[9]==5,"independent four-shot costs reopen");
            check(d3_build_weapon_mod(&base,&out,0,0,loaded,0,&again,&error) && again.size==out.size &&
                  d3_equal(again.data,out.data,out.size),"Magnum re-export is byte-identical");
            d3_free(again.data);
            if(!laser) {
                choices[2]=(D3ModChoice){.weapon=-1,.restore_salvos=requested};
                check(d3_build_weapon_mod(&base,&out,0,0,choices,0,&again,&error) && again.size==base.size &&
                      d3_equal(again.data,base.data,base.size),"restore all Magnum placeholders and offsets");
                d3_free(again.data);
                choices[2].salvos=requested==pair ? four : pair;
                ref=salvo_fixture(dir,requested==pair ? "fours" : "magnum-pairs");
                check(d3_build_weapon_mod(&base,&out,0,0,choices,0,&again,&error) && again.size==ref.size &&
                      d3_equal(again.data,ref.data,ref.size),"switch widths in a single edit");
                d3_free(again.data);d3_free(ref.data);
            }
            d3_free(out.data);
        }
        choices[2]=(D3ModChoice){.weapon=-1,.salvos=D3_PAIR_HOMING|D3_FOUR_HOMING};
        check(!d3_build_weapon_mod(&base,&base,0,0,choices,0,&out,&error),"reject conflicting widths for the same weapon");
    }
    ref=salvo_fixture(dir,"base");
    check(d3_equal(base.data,ref.data,ref.size),"preview never modifies the template");
    d3_free(ref.data);
    check(d3_read_mod_configuration(&base,&invalid,0,choices,info,&error) && !info[0].available && !info[0].built_in,
          "ignore single launchers, mismatched assignments, guided and manual detonation");
    check((info[2].available & four)==D3_MAGNUM_FOUR && (info[2].available & D3_PAIR_HOMING),
          "custom extra points and restricted slots block only incompatible patterns");
    choices[2].salvos=D3_FOUR_HOMING;
    check(!d3_build_weapon_mod(&base,&invalid,0,0,choices,0,&out,&error),"leave custom assignments intact");
    choices[2].salvos=0;
    for(mode=1;mode<=every;mode<<=1) {
        choices[0].salvos=mode;
        check(!d3_build_weapon_mod(&base,&invalid,0,0,choices,0,&out,&error) && error==T(MOD_PATTERN),
              "incompatible choices cannot be forced");
    }
    check(d3_read_mod_configuration(&base,&custom,0,choices,info,&error) && (info[0].built_in & D3_PAIR_HOMING),
          "custom salvo sounds are preserved");
    check((info[2].built_in & D3_FOUR_FRAG) && !(info[2].available & (D3_FOUR_HOMING|D3_PAIR_FRAG)),
          "custom active modes cannot be switched");
    choices[2].salvos=D3_PAIR_FRAG;
    check(!d3_build_weapon_mod(&base,&custom,0,0,choices,0,&out,&error),"preserve custom four-shot sounds");
    choices[2].salvos=0;
    choices[0].restore_salvos=D3_PAIR_HOMING;
    check(!d3_build_weapon_mod(&base,&custom,0,0,choices,0,&out,&error),"do not reset a custom salvo");
    {
        float value;
        char text[48];
        choices[0].restore_salvos=0;
        choices[0].salvos=choices[0].cost_mask=D3_PAIR_HOMING;
        choices[0].salvo_costs[1]=1;
        check(!d3_build_weapon_mod(&base,&custom,0,0,choices,0,&out,&error),"do not reprice a custom salvo");
        choices[0].salvo_costs[1]=1.5f;
        check(!d3_build_weapon_mod(&base,&base,0,0,choices,0,&out,&error),"reject fractional ammunition");
        choices[0].salvo_costs[1]=65536;
        check(!d3_build_weapon_mod(&base,&base,0,0,choices,0,&out,&error),"reject oversized ammunition");
        choices[0].salvos=choices[0].cost_mask=D3_TRIPLE_OMEGA;
        choices[0].salvo_costs[0]=-1;
        check(!d3_build_weapon_mod(&base,&base,0,0,choices,0,&out,&error),"reject negative Omega cost");
        check(d3_parse_salvo_cost(D3_TRIPLE_OMEGA,"0,125",&value) && value==.125f &&
              d3_parse_salvo_cost(D3_TRIPLE_OMEGA,"0.125",&value) && value==.125f,"accept either decimal separator");
        check(!d3_parse_salvo_cost(D3_PAIR_HOMING,"1.5",&value) && !d3_parse_salvo_cost(D3_PAIR_HOMING,"-1",&value) &&
              d3_parse_salvo_cost(D3_MAGNUM_FOUR,"0",&value) && value==0,"only whole nonnegative ammo costs are accepted");
        d3_format_input(text,.00125f);
        check(d3_parse_salvo_cost(D3_TRIPLE_OMEGA,text,&value) && value==.00125f,"round-trip small Omega costs");
    }
    {
        char work[260],game[512],archive[512],installed[512];
        D3WriteReport report;
        D3U8 *hog=d3_alloc(116+base.size);
        snprintf(work,sizeof(work),"%s/salvo-%ld",dir,(long)getpid());
        check(!mkdir(work,0700),"create a separate folder for the salvo installation");
        snprintf(game,sizeof(game),"%s/Table.gam",work);
        snprintf(archive,sizeof(archive),"%s/extra13.hog",work);
        snprintf(installed,sizeof(installed),"%s/extra.gam",work);
        d3_copy(hog,"HOG2",4);
        d3_put32(hog+4,1);
        d3_put32(hog+8,116);
        d3_copy(hog+68,"extra.gam",10);
        d3_put32(hog+108,base.size);
        d3_copy(hog+116,base.data,base.size);
        write_bytes(archive,hog,116+base.size);
        write_bytes(game,invalid.data,invalid.size);
        d3_free(hog);
        for(i=0;i<D3_MOD_SHIPS;i++) choices[i]=(D3ModChoice){.weapon=-1,.salvos=all[i]};
        check(d3_install_weapon_mod(game,0,choices,0,&report),"install from effective archive with no Laser edit");
        ref=salvo_fixture(dir,"all");
        out=read_file(installed);
        check(out.size==ref.size && d3_equal(out.data,ref.data,out.size),"installed salvos match the reference");
        d3_free(ref.data);d3_free(out.data);
        check(d3_read_mod_file(game,installed,loaded,info,&error),"read installed salvos");
        set_salvo_costs(loaded);
        check(d3_install_weapon_mod(game,0,loaded,0,&report) && report.backup[0],"adjust costs using the archive template");
        unlink(report.backup);
        ref=salvo_fixture(dir,"costs");
        out=read_file(installed);
        check(out.size==ref.size && d3_equal(out.data,ref.data,out.size),"installed costs match the shared reference");
        d3_free(ref.data);d3_free(out.data);
        check(d3_read_mod_file(game,installed,loaded,info,&error),"read back installed costs");
        for(i=0;i<D3_MOD_SHIPS;i++) {
            check(loaded[i].salvos==all[i],"installed salvos use the archive as the original template");
            loaded[i].restore_salvos=loaded[i].salvos;
            loaded[i].salvos=0;
        }
        check(d3_install_weapon_mod(game,0,loaded,0,&report) && report.backup[0],"revert installed salvos with backup");
        out=read_file(installed);
        check(out.size==base.size && d3_equal(out.data,base.data,out.size),"restore original archive patterns");
        d3_free(out.data);
        unlink(game);unlink(archive);unlink(installed);unlink(report.backup);
        check(!rmdir(work),"remove all temporary salvo files");
    }
    d3_free(base.data);d3_free(invalid.data);d3_free(custom.data);
}

static void legacy_weapon_mod_test(const char *path) {
    D3ModChoice choices[D3_MOD_SHIPS];
    const char *error;
    int i;

    check(d3_read_mod_file(0,path,choices,0,&error),"the synthetic v1.1 weapon mod can be imported");
    for(i=0;i<D3_MOD_SHIPS;i++)
        check(choices[i].weapon==13 && choices[i].energy==1 && !choices[i].use_secondary_firing_sound &&
              choices[i].can_enable_secondary_firing_sound,"the v1.1 fixture offers the ship's Smart Missile firing sound");
}

static void weapon_mod_test(const char *dir) {
    const int normals[]={3,16,7,48},quads[]={15,0x5A,15,0x3C};
    const D3U8 opaque[]={5,7,0,0,0,0xAB,0xCD,0xEF};
    D3Buffer pages[D3_MOD_SHIPS],baseline,overlay,output,extra_ship;
    D3ModChoice choices[D3_MOD_SHIPS]={{0}};
    D3U32 laser,names,quad,p,base_tail;
    const char *error,*name,*expected;
    char prefix[32],projectile[48],sound[48];
    int v,ship,weapon,mode,i,mask;

    for(v=5;v<=6;v++) {
        baseline.size=0;
        baseline.data=d3_alloc(4*12000);
        for(ship=0;ship<D3_MOD_SHIPS;ship++) {
            snprintf(prefix,sizeof(prefix),"Stock%d-",ship);
            pages[ship]=make_mod_page(v,d3_mod_ship_name(ship),prefix,normals[ship],quads[ship],1);
            d3_copy(baseline.data+baseline.size,pages[ship].data,pages[ship].size);
            baseline.size+=pages[ship].size;
        }

        for(ship=0;ship<D3_MOD_SHIPS;ship++) {
            name=d3_mod_ship_name(ship);
            laser=mod_laser_offset(name);
            quad=laser+(v==6?210:209);
            names=skip_mod_names(pages[ship].data,quad+1,8);
            base_tail=skip_mod_names(pages[ship].data,names,8);

            for(weapon=10;weapon<20;weapon++) {
                snprintf(projectile,sizeof(projectile),"Stock%d-%d",ship,weapon);
                snprintf(sound,sizeof(sound),"Stock%d-Launch%d",ship,weapon);
                expected=weapon==13?sound:"TemplateLaserA";
                for(mode=0;mode<2;mode++) {
                    for(i=0;i<D3_MOD_SHIPS;i++)
                        choices[i].weapon=-1;
                    choices[ship].weapon=weapon;
                    choices[ship].quad_without_upgrade=mode;
                    choices[ship].use_secondary_firing_sound=weapon==13 || weapon==14;

                    check(d3_build_weapon_mod(&baseline,&(D3Buffer){0,0},0,0,choices,20,&output,&error),
                          "ship, secondary projectile and Quad mode serialize");
                    mask=mode?quads[ship]:normals[ship];
                    check(output.size==d3_u32(output.data+1)+1 &&
                          !strcmp((const char*)output.data+7,name) &&
                          d3_float(output.data+laser)==20 && d3_float(output.data+laser+4)==0 &&
                          output.data[quad]==quads[ship] &&
                          output.data[laser+24]==mask && output.data[laser+45]==mask &&
                          !(output.data[quad-(v==6?2:1)]&16) && (v==5 || !(output.data[quad-1]&1)),
                          "mod preserves the ship and Quad mask, selects its normal pattern and uses energy");

                    check(mod_sounds_match(output.data,quad+1,expected,weapon==13?sound:"TemplateLaserB"),
                          "active Laser patterns use the requested sound and retain unused pattern sounds");
                    p=skip_mod_names(output.data,quad+1,8);
                    for(i=0;i<8;i++) {
                        const char *actual=(const char*)output.data+p;
                        if(strcmp(actual,projectile))
                            break;
                        p+=(D3U32)strlen(actual)+1;
                    }
                    check(i==8,"every Laser gunpoint uses the chosen stock secondary projectile");
                    check(output.size-p==pages[ship].size-base_tail &&
                          d3_equal(output.data+p,pages[ship].data+base_tail,output.size-p),
                          "remaining weapon slots retain their original bytes");
                    d3_free(output.data);
                }
            }
        }

        {
            D3Buffer silent_ship=make_mod_page(v,d3_mod_ship_name(0),"Legacy",3,15,0);
            D3ModChoice legacy[D3_MOD_SHIPS]={{.weapon=14},{.weapon=-1},{.weapon=-1},{.weapon=-1}};
            D3ModChoice reopened[D3_MOD_SHIPS];

            check(d3_build_weapon_mod(&silent_ship,&(D3Buffer){0,0},0,0,legacy,20,&output,&error),
                  "legacy mod with empty sound names can be created");
            check(d3_read_mod_configuration(0,&output,0,reopened,0,&error) && reopened[0].weapon==14 &&
                  !reopened[0].use_secondary_firing_sound && !reopened[0].can_enable_secondary_firing_sound,
                  "empty sound names in a legacy mod do not imply that the sound option was used");
            d3_free(output.data);
            d3_free(silent_ship.data);
        }

        extra_ship=make_mod_page(v,d3_mod_ship_name(3),"Overlay",0x11,0x55,1);
        overlay.size=(D3U32)sizeof(opaque)+extra_ship.size;
        overlay.data=d3_alloc(overlay.size);
        d3_copy(overlay.data,opaque,sizeof(opaque));
        d3_copy(overlay.data+sizeof(opaque),extra_ship.data,extra_ship.size);
        d3_free(extra_ship.data);

        for(i=0;i<D3_MOD_SHIPS;i++) {
            choices[i].weapon=13;
            choices[i].quad_without_upgrade=0;
            choices[i].use_secondary_firing_sound=i==3;
        }

        check(d3_build_weapon_mod(&baseline,&overlay,0,0,choices,21,&output,&error),"all four ships can share one add-on");
        laser=mod_laser_offset(d3_mod_ship_name(3));
        p=(D3U32)sizeof(opaque)+laser+(v==6?211:210);
        names=skip_mod_names(output.data,p,8);
        check(d3_equal(output.data,opaque,sizeof(opaque)) && !strcmp((const char*)output.data+names,"Overlay13") &&
              mod_sounds_match(output.data,p,"OverlayLaunch13","OverlayLaunch13"),
              "the overlay ship supplies its own projectile and firing sound");
        if(v==6)
            weapon_mod_file_test(dir,&baseline,&overlay,choices,&output);
        d3_free(output.data);
        check(!d3_build_weapon_mod(&pages[0],&(D3Buffer){0,0},0,0,choices,20,&output,&error),
              "selected ship without a definition is rejected");
        check(!d3_build_weapon_mod(&baseline,&overlay,0,0,choices,0,&output,&error),"nonpositive energy cost is rejected");

        d3_free(overlay.data);
        d3_free(baseline.data);
        for(i=0;i<D3_MOD_SHIPS;i++)
            d3_free(pages[i].data);
    }
}

static void number_tests(void){
    float f;D3I32 n;char s[64];check(d3_number("100,125",&f) && f==100.125f,"decimal comma accepted");check(d3_number("200.5",&f) && f==200.5f,"decimal point accepted");
    check(!d3_number("1,2.3",&f) && !d3_number("NaN",&f) && !d3_number("3.4028236E+38",&f) && !d3_number("1e+",&f),"malformed or overflowing inputs rejected");
    check(d3_number("1,25e+12",&f) && f==1.25e12f,"scientific notation accepts a decimal comma");
    d3_format_float(s,FLT_MAX);
    check(d3_number(s,&f) && f==FLT_MAX,"maximum Float32 value rounds back from its displayed text");
    check(d3_integer("-2147483648",(-2147483647-1),2147483647,&n) && n==(-2147483647-1),"signed minimum score accepted");
    check(!d3_integer("2147483648",(-2147483647-1),2147483647,&n) && !d3_integer("65536",0,65535,&n),"integer overflow rejected");
    d3_format_float(s,100.125f);check(!strcmp(s,"100.125"),"decimal formatting");
}
static void rapid_fire_test(const char *path) {
    D3Buffer source=read_file(path),enabled,disabled,unchanged;
    D3Game *game=parse(&source),*saved;
    D3Options options;
    D3U32 offset=game->player+448;

    check(!d3_rapid_fire(game),"normal recharge displays rapid fire as off");
    d3_current(game,&options);
    options.rapid_fire=1;
    check(d3_edit(game,&options,&enabled) && enabled.size==source.size &&
          d3_float(enabled.data+offset)==0.7f && d3_equal(enabled.data,source.data,offset) &&
          d3_equal(enabled.data+offset+4,source.data+offset+4,source.size-offset-4),
          "enabling rapid fire changes only the weapon recharge multiplier");
    saved=parse(&enabled);
    check(d3_rapid_fire(saved),"enabled rapid fire is recognized after reloading");
    d3_current(saved,&options);
    options.rapid_fire=0;
    check(d3_edit(saved,&options,&disabled) && disabled.size==source.size && d3_equal(disabled.data,source.data,source.size),
          "disabling rapid fire restores normal recharge");

    d3_put_float(source.data+offset,0.5f);
    d3_current(game,&options);
    check(d3_rapid_fire(game) && d3_edit(game,&options,&unchanged) &&
          unchanged.size==source.size && d3_equal(unchanged.data,source.data,source.size),
          "an existing custom multiplier survives an unchanged resave");
    d3_free(unchanged.data);d3_free(disabled.data);d3_free(saved);d3_free(enabled.data);d3_free(game);d3_free(source.data);
}
static void player_decimal_tests(const char *path) {
    const D3Language languages[]={D3_GERMAN,D3_GERMAN_CH,D3_ENGLISH};
    D3Language previous=d3_language();
    D3Buffer source=read_file(path),expected,out;
    D3Game *game=parse(&source);
    D3Options options;
    float value;
    int i;
    d3_current(game,&options);
    options.energy=options.shields=options.afterburner=.01f;
    check(d3_edit(game,&options,&expected),"create reference for hundredths in all three player fields");
    for(i=0;i<3;i++) {
        char energy[48],shields[48],ab[48],draft[]="+0,0100e+1";
        int comma=languages[i]==D3_GERMAN;
        d3_set_language(languages[i]);
        d3_current(game,&options);
        d3_format_input(energy,options.energy);
        d3_format_input(shields,options.shields);
        d3_format_input(ab,options.afterburner);
        check(!strcmp(energy,comma?"100,125":"100.125") && !strcmp(shields,comma?"87,25":"87.25") &&
              !strcmp(ab,comma?"3,125":"3.125"),"player controls use the selected decimal separator");
        d3_localize_number(draft);
        check(!strcmp(draft,comma?"+0,0100e+1":"+0.0100e+1"),"changing the separator preserves digits and exponent");
        d3_format_input(energy,FLT_MAX);
        d3_format_input(shields,.000125f);
        check(d3_player_number(energy,0,&value) && value==FLT_MAX &&
              d3_player_number(shields,0,&value) && value==.000125f,"large and tiny player values round-trip");
        for (int j=0;j<2;j++) {
            const char *input=j ? "0,01" : "0.01";
            check(d3_player_number(input,0,&options.energy) && d3_player_number(input,0,&options.shields) &&
                  d3_player_number(input,1,&options.afterburner) && d3_edit(game,&options,&out) &&
                  out.size==expected.size && d3_equal(out.data,expected.data,out.size),
                  "both spellings save identical bytes in every language");
            d3_free(out.data);
        }
    }
    check(!d3_player_number("0,0.1",0,&value) && !d3_player_number("-1",0,&value) &&
          !d3_player_number("1000000.5",1,&value) && d3_player_number("1000000",1,&value),
          "reject invalid player inputs and enforce the afterburner limit");
    d3_set_language(previous);
    d3_free(expected.data);d3_free(game);d3_free(source.data);
}
static void player_value_tests(const char *path) {
    D3Buffer source=read_file(path),out,again;
    D3Game *game=parse(&source),*saved;
    D3Options options;
    d3_current(game,&options);
    check(d3_number("999999",&options.energy),"high-value preset can be parsed");
    options.shields=options.afterburner=options.energy;
    check(d3_edit(game,&options,&out),"high values for energy, shields and afterburner can be saved");
    saved=parse(&out);
    d3_current(saved,&options);
    check(options.energy==999999 && options.shields==999999 && options.afterburner==999999,
          "high values for all three supplies reopen exactly");
    d3_free(saved);d3_free(out.data);

    d3_current(game,&options);
    options.energy=options.shields=FLT_MAX;
    check(d3_edit(game,&options,&out),"maximum energy and shields can be saved");
    saved=parse(&out);
    d3_current(saved,&options);
    check(options.energy==FLT_MAX && options.shields==FLT_MAX,"maximum Float32 energy and shields reopen exactly");
    check(d3_edit(saved,&options,&again) && again.size==out.size && d3_equal(again.data,out.data,out.size),
          "maximum Float32 values survive an unchanged resave");
    d3_free(again.data);d3_free(saved);d3_free(out.data);d3_free(game);d3_free(source.data);
}
static void manager_test(const char *dir,const char *work) {
    char path[260],active[260],backup[260];
    D3WriteReport report;
    D3Buffer a,b,read;
    check(d3_managed_name("saveg000",0)==D3_ACTIVE && d3_managed_name("EXTRA.GAM",1)==D3_ACTIVE,
          "exact active names in their own views");
    check(d3_managed_name("SAVEG007.bak-20240229-235959-001-aBc123",0)==D3_BACKUP &&
          d3_managed_name("extra.gam.bak-20261024-210000-999",1)==D3_BACKUP,
          "both valid backup formats recognized");
    check(!d3_managed_name("saveg001.cnt",0) && !d3_managed_name("saveg001.edited",0) &&
          !d3_managed_name("saveg000.bak-20260229-120000-0",0) &&
          !d3_managed_name("saveg007.bak-20261024-210000-1000",0) &&
          !d3_managed_name("extra.gam.bak-20261024-210000-001-abcdef.zip",1) &&
          !d3_managed_name("extra.gam",0) && !d3_managed_name("saveg000",1),
          "sidecars, copies, invalid dates and unrelated files ignored");
    snprintf(path,sizeof(path),"%s/fixture98",dir);a=read_file(path);
    snprintf(path,sizeof(path),"%s/fixture98-loadout",dir);b=read_file(path);
    snprintf(active,sizeof(active),"%s/saveg000",work);
    snprintf(backup,sizeof(backup),"%s/saveg000.bak-20261024-203000-123-a1b2c3",work);
    write_bytes(active,a.data,a.size);write_bytes(backup,b.data,b.size);
    d3_test_move_count=0;d3_test_fail_move_a=2;
    check(!d3_manage_file(backup,0,D3_BACKUP,1,&report) && !report.recovery[0],
          "failed promotion rolls back the original slot");
    d3_test_fail_move_a=0;
    read=read_file(active);check(read.size==a.size && !memcmp(read.data,a.data,a.size) && !access(backup,F_OK),
          "both files survive a failed restore");d3_free(read.data);
    check(!d3_manage_file(backup,0,D3_BACKUP,0,&report),"new active file aborts restore");
    check(d3_manage_file(backup,0,D3_BACKUP,1,&report) && access(backup,F_OK),"restore consumes selected backup");
    read=read_file(active);check(read.size==b.size && !memcmp(read.data,b.data,b.size),"restored save byte identical");d3_free(read.data);
    read=read_file(report.backup);check(read.size==a.size && !memcmp(read.data,a.data,a.size),"previous active preserved byte for byte");d3_free(read.data);
    unlink(report.backup);
    check(d3_manage_file(active,0,D3_ACTIVE,1,&report) && access(active,F_OK),"deactivate slot without deletion");
    strcpy(path,report.backup);
    check(d3_manage_file(path,0,D3_BACKUP,0,&report) && !access(active,F_OK),"reactivate when slot is empty");
    write_bytes(backup,a.data,25);
    check(!d3_manage_file(backup,0,D3_BACKUP,1,&report) && !access(backup,F_OK),"reject corrupt backup before renaming");
    unlink(backup);unlink(active);d3_free(a.data);d3_free(b.data);
    snprintf(path,sizeof(path),"%s/salvos-laser.gam",dir);a=read_file(path);
    snprintf(active,sizeof(active),"%s/extra.gam",work);
    check(!d3_can_uninstall_mod(active),"missing extra.gam disables uninstall");
    write_bytes(active,a.data,3);
    check(!d3_can_uninstall_mod(active) && !d3_manage_file(active,1,D3_ACTIVE,1,&report) &&
          !access(active,F_OK) && !report.backup[0],"broken extra.gam cannot be uninstalled");
    write_bytes(active,a.data,a.size);
    check(d3_can_uninstall_mod(active),"valid ship table enables uninstall");
    check(d3_manage_file(active,1,D3_ACTIVE,1,&report),"uninstall by rename");
    strcpy(backup,report.backup);
    check(d3_manage_file(backup,1,D3_BACKUP,0,&report),"restore loose GAM from suffix");
    read=read_file(active);check(read.size==a.size && !memcmp(read.data,a.data,a.size),"mod round trip byte identical");
    unlink(active);d3_free(read.data);d3_free(a.data);
}

int main(int argc,char **argv){
    const char *names[]={"fixture98","fixture98-noeffects","fixture98-guided","fixture98-snapshot","fixture98-v1","fixture98-v0"};char path[260],work[260];int i;
    if(argc<2)return 2;hash_test();number_tests();
    for(i=0;i<6;i++){snprintf(path,260,"%s/%s",argv[1],names[i]);fixture(path,i==0 && argc>2?argv[2]:0);}
    snprintf(path,260,"%s/fixture98-loadout",argv[1]);loadout_tests(path);
    snprintf(path,260,"%s/fixture98-standard-loadout",argv[1]);clear_loadout_test(path);
    snprintf(path,260,"%s/fixture98-guidebot",argv[1]);guidebot_tests(path);
    snprintf(path,260,"%s/weapon-mod-1.1.gam",argv[1]);legacy_weapon_mod_test(path);
    mod_energy_tests(argv[1]);
    salvo_tests(argv[1]);
    primary_tests(argv[1]);
    localization_test();
    snprintf(work,260,"%s/io-%ld",argv[1],(long)getpid());if(mkdir(work,0700))return 2;
    integrity_tests(argv[1],work);
    manager_test(argv[1],work);
    snprintf(path,260,"%s/fixture98",argv[1]);player_decimal_tests(path);player_value_tests(path);rapid_fire_test(path);experimental_primary_test(path);file_tests(path,work);table_tests(work);weapon_mod_test(work);check(rmdir(work)==0,"all temporary file-test artifacts cleaned");
    printf("\n%d assertions passed. Windows 98 runtime and in-game loading remain untested.\n",assertions);return 0;
}
