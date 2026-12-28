/* SPDX-License-Identifier: GPL-3.0-or-later
 * ANSI Win32 GUI. No .NET, Unicode layer, CRT, MFC or external VC runtime.
 */
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <commctrl.h>
#include <commdlg.h>
#include <shellapi.h>
#include <limits.h>
#include "d3core.h"
#include "d3text.h"
#include "d3files.h"
#include "version.h"
#include "salvos.h"
#include "manager.h"

enum {ID_OPEN=100,ID_SAVE,ID_COPY,ID_RESET,ID_LIMITS,ID_LANGUAGE,ID_TAB,ID_MANAGE_SAVES,
ID_SAVE_FOLDER,ID_GAME_FOLDER,ID_SAVE_NAME,ID_SAVE_DETAILS,
ID_ENERGY=120,ID_SHIELDS,ID_AB,ID_LIVES,ID_SCORE,ID_ENERGY_MAX,ID_SHIELD_MAX,ID_AB_MAX,ID_ENERGY_HIGH,ID_SHIELD_HIGH,ID_AB_HIGH,
ID_GOD=140,ID_CLOAK,ID_COOLER,ID_CONVERTER,ID_QUAD,ID_MAP,ID_GOD_RENEW,ID_CLOAK_RENEW,ID_RAPID_FIRE,
ID_PRIMARY=160,ID_SECONDARY,ID_CHECK,
ID_ALL_PRI=170,ID_NONE_PRI,ID_CAP_PRI,ID_STORE_PRI,ID_ALL_SEC,ID_NONE_SEC,ID_CAP_SEC,ID_STORE_SEC,
ID_OWN=200,ID_AMMO=240,ID_MAX=280,
ID_CARGO_COUNT=320,ID_COUNTERMEASURE_COUNT=330,ID_SHIP_UNLOCK=340,ID_BLACK_PYRO_UNLOCK=350,ID_BLACK_PYRO_PREFER,
ID_COUNTERMEASURE_OWN=360,ID_COUNTERMEASURE_MAX=370,ID_COUNTERMEASURE_ACTIVE=380,ID_ALL_COUNTERMEASURES,ID_NONE_COUNTERMEASURES,ID_CAP_COUNTERMEASURES,
ID_GUIDEBOT_NAME=390,ID_GUIDEBOT_CHATTER,ID_GUIDEBOT_SUPPLY=400,ID_GUIDEBOT_MAX=410,
ID_GUIDEBOT_CLEAR=420,ID_GUIDEBOT_SELECT_ALL,ID_GUIDEBOT_FILL_OWNED,
ID_ABOUT_LICENSE=430,ID_ABOUT_REPOSITORY,ID_BUILD_COMMIT,
ID_ABOUT_NOTICES,ID_ABOUT_HISTORICAL_LICENSE,ID_ABOUT_GCC_EXCEPTION,
ID_MOD_BASE=440,ID_MOD_EXTRA,ID_MOD_RESET_EXTRA,ID_MOD_EXPORT,ID_MOD_INSTALL,ID_OPEN_MOD_TAB,ID_MOD_UNINSTALL,ID_MANAGE_MODS,
ID_MOD_ENERGY=448,ID_INPUT_WARNING,ID_MOD_EDIT_SHIP=450,ID_MOD_SUMMARY=454,
ID_CARGO_NOTE=460,ID_GUIDEBOT_NOTE=462};
enum {PLAYER_PAGE,PRIMARY_PAGE,SECONDARY_PAGE,COUNTERMEASURE_PAGE,INVENTORY_PAGE,GUIDEBOT_PAGE,REVIEW_PAGE,HELP_PAGE,MOD_PAGE,PAGE_COUNT};
enum {OPEN_DIALOG,SAVE_DIALOG,EXPORT_GAM_DIALOG,LIMITS_DIALOG};
enum {MOD_REFRESH_PATHS,MOD_REFRESH_SOUNDS,MOD_RELOAD_SETTINGS};
enum {STATUS_TOP=495,STATUS_HEIGHT=32,VERSION_HEIGHT=16};
#define INVALID_COST_COLOR RGB(255,242,168)
typedef struct {HWND hwnd;int page,needs_file;D3Text caption;} Widget;
static HINSTANCE instance;
static HWND main_window,tab,status,hint,review,language_button,header_tips;
static char save_folder[D3_PATH],save_details[512];
static HWND version_label,disabled_tab_captions[REVIEW_PAGE];
static int active_page=HELP_PAGE;
static HFONT font,title_font,commit_font;
static Widget widgets[352];static int widget_count,loading,dirty;
static HWND energy,shields,afterburner,lives,score,god,cloak,cooler,converter,quad,full_map,god_time,cloak_time,map_info;
static HWND god_renew,cloak_renew,rapid_fire;
static HWND owned[D3_WEAPON_COUNT],ammo[D3_WEAPON_COUNT],max_buttons[D3_WEAPON_COUNT],cap_labels[D3_WEAPON_COUNT],primary,secondary;
static HWND cargo_counts[D3_CARGO_TYPES],countermeasure_counts[D3_COUNTERMEASURE_TYPES];
static HWND countermeasure_owned[D3_COUNTERMEASURE_TYPES],countermeasure_max[D3_COUNTERMEASURE_TYPES];
static HWND countermeasure_active,extra_countermeasures;
static HWND cargo_note[D3_CARGO_TYPES],countermeasure_limit[D3_COUNTERMEASURE_TYPES],equipment_note;
static int countermeasure_choices[1+D3_COUNTERMEASURE_TYPES+D3_MAX_ITEMS],countermeasure_choice_count;
static HWND unlock_ships[D3_STANDARD_SHIPS],saved_inventory;
static HWND unlock_black_pyro,prefer_black_pyro_button;
static int prefer_black_pyro;
static HWND guidebot_info,guidebot_name,guidebot_chatter,guidebot_shield,guidebot_supplies[D3_GUIDEBOT_POWERUPS];
static HWND guidebot_max[D3_GUIDEBOT_POWERUPS];
static HWND guidebot_clear,guidebot_select_all,guidebot_fill_owned;
static HWND mod_energy,input_warning,mod_summary[D3_MOD_SHIPS];
static HBRUSH invalid_cost_brush;
static int mod_energy_invalid;
static HWND invalid_player[3];
static D3ModInfo mod_info[D3_MOD_SHIPS];
static D3ModChoice mod_choices[D3_MOD_SHIPS];
static int mod_imported_salvos[D3_MOD_SHIPS];
static HWND primary_mod_hint,mod_base_name,mod_extra_name,mod_target,mod_reset_extra,mod_install,mod_uninstall,mod_manage,mod_energy_hint;
static int mod_settings_start,mod_settings_end;
static char mod_game_folder[D3_PATH],mod_extra_path[D3_PATH];
static int saved_secondary_primary=-1;
static int mod_mixed_energy;
static D3Game *game;
static int inspecting_backup;
static D3Buffer opened;
static D3U8 original_hash[32];
static char opened_path[260],caps_ship[128];
static D3U16 caps[21];static int caps_loaded;
static const char high_player_value[]="999999";
#define REPOSITORY_URL "https://github.com/ixylon88/Descent3_Trainer"
static const char historical_license_file[]="docs\\origin\\LICENSE-MIT-from-old-Win98-package.txt";
static const char gcc_exception_file[]="COPYING.RUNTIME";
static int god_request=-1,cloak_request=-1,cooler_request=-1,converter_request=-1,quad_request=-1;
static int rapid_fire_request=-1;
static const D3Text page_names[PAGE_COUNT]={D3_TEXT_PLAYER_TAB,D3_TEXT_PRIMARY_TAB,D3_TEXT_SECONDARY_TAB,
    D3_TEXT_COUNTERMEASURE_TAB,D3_TEXT_INVENTORY_TAB,D3_TEXT_GUIDEBOT_TAB,D3_TEXT_REVIEW_TAB,D3_TEXT_HELP_TAB,D3_TEXT_MOD_TAB};
static const D3Text weapon_names[]={
    D3_TEXT_WEAPON_LASER,D3_TEXT_WEAPON_VAUSS,D3_TEXT_WEAPON_MICROWAVE,D3_TEXT_WEAPON_PLASMA,D3_TEXT_WEAPON_FUSION,
    D3_TEXT_WEAPON_SUPER_LASER,D3_TEXT_WEAPON_MASS_DRIVER,D3_TEXT_WEAPON_NAPALM,D3_TEXT_WEAPON_EMD_GUN,D3_TEXT_WEAPON_OMEGA,
    D3_TEXT_WEAPON_CONCUSSION,D3_TEXT_WEAPON_HOMING,D3_TEXT_WEAPON_IMPACT_MORTAR,D3_TEXT_WEAPON_SMART,D3_TEXT_WEAPON_MEGA,
    D3_TEXT_WEAPON_FRAG,D3_TEXT_WEAPON_GUIDED,D3_TEXT_WEAPON_NAPALM_ROCKET,D3_TEXT_WEAPON_CYCLONE,D3_TEXT_WEAPON_BLACK_SHARK
};
static const D3Text countermeasure_names[]={D3_TEXT_COUNTERMEASURE_CHAFF,D3_TEXT_COUNTERMEASURE_BETTY,
    D3_TEXT_COUNTERMEASURE_SEEKER_MINE,D3_TEXT_COUNTERMEASURE_GUNBOY,D3_TEXT_COUNTERMEASURE_PROX_MINE};

static int checked(HWND h){return SendMessageA(h,BM_GETCHECK,0,0)==BST_CHECKED;}
static void check(HWND h,int on){SendMessageA(h,BM_SETCHECK,on?BST_CHECKED:BST_UNCHECKED,0);}
static void text(HWND h,const char *s){SetWindowTextA(h,s);}
static void get_text(HWND h,char *s,int cap){GetWindowTextA(h,s,cap);}
static void set_status(const char *s){text(status,s);}
static HWND first_invalid_player(void) {
    int i;
    for (i=0;i<3;i++) if (invalid_player[i]) return invalid_player[i];
    return 0;
}
static void show_input_warning(void) {
    char message[200]="";
    HWND bad;
    if (!status || !input_warning) return;
    if (active_page==MOD_PAGE && mod_energy_invalid)
        d3_string(message,sizeof(message),T(MOD_ENERGY_RANGE));
    if (game && active_page==PLAYER_PAGE && (bad=first_invalid_player())) {
        if (bad==afterburner) d3_string(message,sizeof(message),T(BAD_AFTERBURNER));
        else {
            d3_string(message,sizeof(message),bad==energy ? T(ENERGY) : T(SHIELDS));
            d3_append(message,sizeof(message),T(BAD_PLAYER_VALUE));
        }
    }
    text(input_warning,message);
    ShowWindow(status,message[0] ? SW_HIDE : SW_SHOWNA);
    ShowWindow(input_warning,message[0] ? SW_SHOWNA : SW_HIDE);
}
static void refresh_player_inputs(int localize) {
    HWND fields[]={energy,shields,afterburner};
    int i;
    for (i=0;i<3;i++) {
        char draft[64];
        float value;
        HWND field=fields[i];
        get_text(field,draft,sizeof(draft));
        int valid=d3_player_number(draft,field==afterburner,&value);
        if (valid && localize) {
            d3_localize_number(draft);
            text(field,draft);
        }
        HWND bad=valid ? 0 : field;
        if (invalid_player[i]!=bad) {
            invalid_player[i]=bad;
            InvalidateRect(field,0,TRUE);
        }
    }
    show_input_warning();
}
static HBRUSH invalid_cost_color(HDC dc) {
    SetTextColor(dc,RGB(0,0,0));
    SetBkColor(dc,INVALID_COST_COLOR);
    return invalid_cost_brush;
}
static void show_error(HWND owner,const char *s) {
    set_status(s);
    MessageBoxA(owner,s,T(ERROR_TITLE),MB_OK|MB_ICONEXCLAMATION);
}
static void error_box(const char *s){show_error(main_window,s);}
static void changed(void){if(!loading && game){dirty=1;SetWindowTextA(main_window,"* Descent 3 Savegame Editor - Windows 98");set_status(T(DIRTY));}}
static HWND control(const char *cls,const char *label,DWORD style,int x,int y,int w,int h,int id,int page,int needs_file){
    if (page<0) style|=WS_VISIBLE;
    HWND hwnd=CreateWindowExA(d3_string_equal(cls,"EDIT")?WS_EX_CLIENTEDGE:0,cls,label,
        WS_CHILD|WS_CLIPSIBLINGS|style,x,y,w,h,main_window,(HMENU)(INT_PTR)id,instance,0);
    SendMessageA(hwnd,WM_SETFONT,(WPARAM)font,TRUE);
    widgets[widget_count].hwnd=hwnd;widgets[widget_count].page=page;widgets[widget_count].needs_file=needs_file;widget_count++;
    return hwnd;
}
static HWND label(const char *s,int x,int y,int w,int h,int page){return control("STATIC",s,SS_LEFT,x,y,w,h,0,page,0);}
static HWND button(const char *s,int x,int y,int w,int id,int page,int needs){return control("BUTTON",s,BS_PUSHBUTTON|WS_TABSTOP,x,y,w,24,id,page,needs);}
static HWND checkbox(const char *s,int x,int y,int w,int id,int page){return control("BUTTON",s,BS_AUTOCHECKBOX|WS_TABSTOP,x,y,w,20,id,page,1);}
static HWND edit(int x,int y,int w,int id,int page,int numeric){
    HWND h=control("EDIT","",ES_AUTOHSCROLL|WS_TABSTOP|(numeric?ES_NUMBER:0),x,y,w,22,id,page,1);SendMessageA(h,EM_LIMITTEXT,40,0);return h;
}
static void group(const char *s,int x,int y,int w,int h,int page){control("BUTTON",s,BS_GROUPBOX,x,y,w,h,0,page,0);}
static HWND remember_caption(HWND hwnd,D3Text caption) {
    widgets[widget_count-1].caption=caption;
    return hwnd;
}
static HWND local_label(D3Text caption,int x,int y,int w,int h,int page) {
    return remember_caption(label(d3_text(caption),x,y,w,h,page),caption);
}
static HWND local_button(D3Text caption,int x,int y,int w,int id,int page,int needs_file) {
    return remember_caption(button(d3_text(caption),x,y,w,id,page,needs_file),caption);
}
static HWND local_checkbox(D3Text caption,int x,int y,int w,int id,int page) {
    return remember_caption(checkbox(d3_text(caption),x,y,w,id,page),caption);
}
/* Child windows are created at the bottom of the sibling Z order.
   Create group frames after their contents so they paint behind them. */
static void local_group(D3Text caption,int x,int y,int w,int h,int page) {
    group(d3_text(caption),x,y,w,h,page);
    widgets[widget_count-1].caption=caption;
}
/* Use the parent rectangle for disabled buttons and static text. Enabled
   buttons receive their own mouse messages, so register their HWND too. */
static const struct {int id;D3Text tip;} header_items[]={
    {ID_OPEN,D3_TEXT_OPEN_TIP},{ID_SAVE,D3_TEXT_SAVE_TIP},
    {ID_MANAGE_SAVES,D3_TEXT_MANAGE_SAVES_TIP},{ID_COPY,D3_TEXT_COPY_TIP},
    {ID_RESET,D3_TEXT_RESET_TIP},{ID_LIMITS,D3_TEXT_LIMITS_TIP},
    {ID_LANGUAGE,D3_TEXT_LANGUAGE_TIP},{ID_SAVE_FOLDER,D3_TEXT_NONE},
    {ID_GAME_FOLDER,D3_TEXT_NONE},{ID_SAVE_NAME,D3_TEXT_NONE},{ID_SAVE_DETAILS,D3_TEXT_NONE}
};

static void make_header_tips(void) {
    TOOLINFOA tool;
    unsigned int i;
    header_tips=CreateWindowExA(WS_EX_TOPMOST,TOOLTIPS_CLASSA,0,WS_POPUP|TTS_ALWAYSTIP|TTS_NOPREFIX,
        CW_USEDEFAULT,CW_USEDEFAULT,CW_USEDEFAULT,CW_USEDEFAULT,main_window,0,instance,0);
    if(!header_tips) return;
    SendMessageA(header_tips,TTM_SETMAXTIPWIDTH,0,480);
    d3_zero(&tool,sizeof(tool));
    tool.cbSize=sizeof(tool);
    tool.hwnd=main_window;
    tool.lpszText=LPSTR_TEXTCALLBACKA;
    for(i=0;i<sizeof(header_items)/sizeof(header_items[0]);i++) {
        HWND child=GetDlgItem(main_window,header_items[i].id);
        tool.uFlags=TTF_SUBCLASS;
        tool.uId=header_items[i].id;
        GetWindowRect(child,&tool.rect);
        MapWindowPoints(0,main_window,(POINT*)&tool.rect,2);
        SendMessageA(header_tips,TTM_ADDTOOLA,0,(LPARAM)&tool);
        if(header_items[i].tip!=D3_TEXT_NONE) {
            tool.uFlags=TTF_IDISHWND|TTF_SUBCLASS;
            tool.uId=(UINT_PTR)child;
            SendMessageA(header_tips,TTM_ADDTOOLA,0,(LPARAM)&tool);
        }
    }
}

static const char *header_tip(UINT_PTR id) {
    unsigned int i;
    if(id==ID_SAVE_FOLDER) return save_folder;
    if(id==ID_GAME_FOLDER) return mod_game_folder;
    if(id==ID_SAVE_NAME) return opened_path;
    if(id==ID_SAVE_DETAILS) return save_details;
    for(i=0;i<sizeof(header_items)/sizeof(header_items[0]);i++) {
        int key=header_items[i].id;
        if(id==(UINT_PTR)key || id==(UINT_PTR)GetDlgItem(main_window,key))
            return d3_text(header_items[i].tip);
    }
    return "";
}

static void append_number(char *out,D3U32 capacity,D3U32 value){char s[24];d3_format_u32(s,value);d3_append(out,capacity,s);}

static void show_save_header(const char *location) {
    const char *name=T(NO_SAVE);
    if(game) {
        name=opened_path+d3_length(opened_path);
        while(name>opened_path && name[-1]!='\\' && name[-1]!='/') name--;
        d3_parent_folder(opened_path,save_folder);
        d3_string(save_details,sizeof(save_details),game->callsign);
        d3_append(save_details,sizeof(save_details)," | ");
        d3_append(save_details,sizeof(save_details),d3_ship(game));
        d3_append(save_details,sizeof(save_details)," | ");
        d3_append(save_details,sizeof(save_details),game->mission);
        d3_append(save_details,sizeof(save_details)," / Level ");
        append_number(save_details,sizeof(save_details),(D3U32)game->level);
    } else {
        if(location) d3_string(save_folder,sizeof(save_folder),location);
        d3_string(save_details,sizeof(save_details),T(OPEN_HINT));
    }
    D3U32 length=d3_length(save_folder);
    if(length>3 && save_folder[length-1]=='\\') save_folder[length-1]=0;
    text(GetDlgItem(main_window,ID_SAVE_NAME),name);
    text(GetDlgItem(main_window,ID_SAVE_DETAILS),save_details);
    text(GetDlgItem(main_window,ID_SAVE_FOLDER),*save_folder?save_folder:"-");
}

static void refresh_uninstall(void) {
    char game_data[D3_PATH],target[D3_PATH];
    int valid=d3_mod_game_data_path(mod_game_folder,game_data) &&
              d3_mod_destination(game_data,target) && d3_can_uninstall_mod(target);
    EnableWindow(mod_uninstall,valid);
}

static int page_available(int page) {
    return page>=0 && page<PAGE_COUNT && (game || page>=REVIEW_PAGE);
}
static void refresh_disabled_tabs(void) {
    /* Tab items have no disabled state. Cover their captions without resizing them. */
    for (int page=0; page<REVIEW_PAGE; page++) {
        HWND caption=disabled_tab_captions[page];
        RECT item;
        if (page_available(page) || !SendMessageA(tab,TCM_GETITEMRECT,page,(LPARAM)&item) || item.left<0) {
            ShowWindow(caption,SW_HIDE);
            continue;
        }
        MapWindowPoints(tab,main_window,(POINT*)&item,2);
        text(caption,d3_text(page_names[page]));
        SetWindowPos(caption,0,item.left+3,item.top+3,item.right-item.left-6,
            item.bottom-item.top-5,SWP_NOZORDER|SWP_NOACTIVATE|SWP_SHOWWINDOW);
    }
}
static void show_page(int page) {
    int i;
    active_page=page;
    show_input_warning();
    if(page==MOD_PAGE) refresh_uninstall();
    for (i=0; i<widget_count; i++)
        if (widgets[i].page>=0 && widgets[i].page!=page) ShowWindow(widgets[i].hwnd,SW_HIDE);
    for (i=0; i<widget_count; i++)
        if (widgets[i].page==page && (widgets[i].hwnd!=mod_reset_extra || mod_extra_path[0]))
            ShowWindow(widgets[i].hwnd,SW_SHOWNA);
    ShowWindow(hint,page==PRIMARY_PAGE || page==SECONDARY_PAGE ? SW_SHOWNA : SW_HIDE);
    refresh_disabled_tabs();
}
static void select_page(int page) {
    if (!page_available(page)) return;
    SendMessageA(tab,TCM_SETCURSEL,(WPARAM)page,0);
    show_page(page);
}
static void enable_controls(void) {
    int i;
    for(i=0;i<widget_count;i++)
        if(widgets[i].needs_file) EnableWindow(widgets[i].hwnd,game!=0);
    if(inspecting_backup) EnableWindow(GetDlgItem(main_window,ID_SAVE),FALSE);
}
static int use_caps(void){return game && caps_loaded && d3_string_iequal(caps_ship,d3_ship(game));}
static int uses_ammo(int i){return i>=10 || i==1 || i==6 || i==7;}
static void refresh_weapons(int normalize){
    int i,p,s,first,old_loading=loading;char buffer[32];
    if(!game)return;
    for(i=0;i<20;i++){
        EnableWindow(ammo[i],checked(owned[i]) && uses_ammo(i));EnableWindow(max_buttons[i],checked(owned[i]) && uses_ammo(i));
        if(!uses_ammo(i))text(cap_labels[i],T(ENERGY_WEAPON));else if(use_caps()){d3_format_u32(buffer,caps[i]);text(cap_labels[i],buffer);}else text(cap_labels[i],T(LIMIT_NOT_LOADED));
    }
    text(hint,use_caps()?T(LIMITS_HINT):T(LIMITS_MISSING_HINT));
    if(normalize){
        loading=1;p=(int)SendMessageA(primary,CB_GETCURSEL,0,0);
        if(saved_secondary_primary>=0 && !checked(owned[saved_secondary_primary]))
            saved_secondary_primary=-1;
        if(saved_secondary_primary<0 && (p<0 || p>=10 || !checked(owned[p]))) {
            for(first=0;first<10;first++)if(checked(owned[first]))break;
            SendMessageA(primary,CB_SETCURSEL,first==10?(WPARAM)-1:(WPARAM)first,0);
        }
        s=(int)SendMessageA(secondary,CB_GETCURSEL,0,0)+9;
        if(s<10 || !checked(owned[s])){for(first=10;first<20;first++)if(checked(owned[first]))break;SendMessageA(secondary,CB_SETCURSEL,first==20?0:(WPARAM)(first-9),0);}
        loading=old_loading;
    }
}
static void effect_label(HWND h,int request,int on,float duration){char s[100],n[48];if(request>=0){text(h,request?T(EFFECT_LONG_PENDING):T(EFFECT_OFF_PENDING));return;}if(!on){text(h,T(EFFECT_OFF));return;}if(duration>=1e8f){text(h,T(EFFECT_LONG));return;}d3_string(s,100,T(SAVED_PREFIX));d3_format_float(n,duration);d3_append(s,100,n);d3_append(s,100,T(REMAINING));text(h,s);}
static void refresh_effect_timers(void) {
    effect_label(god_time,god_request,d3_god(game),d3_float(game->data+game->player+116));
    effect_label(cloak_time,cloak_request,d3_cloak(game),game->object.has_effect?d3_float(game->data+game->object.effect+12):0);
    EnableWindow(god_renew,d3_god(game) && god_request<0);
    EnableWindow(cloak_renew,d3_cloak(game) && cloak_request<0);
}
static void file_report(char *out,D3U32 cap){
    int i;char hash[65];const char *hex="0123456789abcdef";
    for(i=0;i<32;i++){hash[2*i]=hex[original_hash[i]>>4];hash[2*i+1]=hex[original_hash[i]&15];}hash[64]=0;
    d3_string(out,cap,T(FILE_HEADING));d3_append(out,cap,opened_path);d3_append(out,cap,"\r\n\r\nSHA-256: ");d3_append(out,cap,hash);
    d3_append(out,cap,"\r\nFormat: ");append_number(out,cap,(D3U32)game->version);d3_append(out,cap,T(PLAYER_LAYOUT));d3_append(out,cap,game->callsign);
    d3_append(out,cap,T(SHIP_LABEL));d3_append(out,cap,d3_ship(game));
    d3_append(out,cap,T(ITEM_TYPES));append_number(out,cap,(D3U32)game->inventory.count);
    d3_append(out,cap,T(MEASURE_TYPES));append_number(out,cap,(D3U32)game->countermeasures.count);d3_append(out,cap,T(TYPE_SUFFIX));
}
static void load_supply_counts(HWND *inputs,int countermeasure,int size) {
    int i,count;
    char value[24];
    for (i=0; i<size; i++) {
        count=d3_supply_count(game,countermeasure,i);
        EnableWindow(inputs[i],count>=0);
        if (count<0) text(inputs[i],"-");
        else {
            d3_format_u32(value,(D3U32)count);
            text(inputs[i],value);
        }
    }
}
static const char *inventory_name(const D3Item *item,char id[32]) {
    char value[24];
    if (item->name[0]) return item->name;
    d3_format_i32(value,item->id<0 ? item->original_id : item->id);
    d3_string(id,32,"ID ");
    d3_append(id,32,value);
    return id;
}
static void add_inventory_row(HWND list,const D3Item *item) {
    char row[600],id[32];
    d3_string(row,sizeof(row),inventory_name(item,id));
    d3_append(row,sizeof(row)," x ");
    append_number(row,sizeof(row),(D3U32)item->count);
    SendMessageA(list,LB_ADDSTRING,0,(LPARAM)row);
}
static int present_countermeasure(int choice) {
    return choice>=D3_COUNTERMEASURE_TYPES || (choice>=0 && checked(countermeasure_owned[choice]));
}
static void refresh_countermeasures(int normalize) {
    int i,selected;
    char value[24];
    D3I32 count;
    for (i=0; i<D3_COUNTERMEASURE_TYPES; i++) {
        int available=d3_supply_count(game,1,i)>=0;
        int owned;
        get_text(countermeasure_counts[i],value,sizeof(value));
        if (d3_integer(value,0,1000000,&count)) check(countermeasure_owned[i],count>0);
        else if (!available) check(countermeasure_owned[i],0);
        owned=available && checked(countermeasure_owned[i]);
        EnableWindow(countermeasure_owned[i],available);
        EnableWindow(countermeasure_counts[i],owned);
        EnableWindow(countermeasure_max[i],owned);
    }
    if (!normalize) return;
    selected=(int)SendMessageA(countermeasure_active,CB_GETCURSEL,0,0);
    if (selected>=0 && present_countermeasure(countermeasure_choices[selected])) return;
    for (i=1; i<countermeasure_choice_count; i++) if (present_countermeasure(countermeasure_choices[i])) break;
    SendMessageA(countermeasure_active,CB_SETCURSEL,i==countermeasure_choice_count ? 0 : (WPARAM)i,0);
}
static int add_countermeasure_choice(int row,const char *name) {
    int index=(int)SendMessageA(countermeasure_active,CB_ADDSTRING,0,(LPARAM)name);
    if (index>=0) {
        countermeasure_choices[index]=row;
        countermeasure_choice_count++;
    }
    return index;
}
static void load_countermeasure_choices(void) {
    const D3Inventory *list=&game->countermeasures;
    const D3Item *active=list->count ? &list->items[list->selected] : 0;
    int i,j,index,selection=0;
    char id[32];
    SendMessageA(countermeasure_active,CB_RESETCONTENT,0,0);
    SendMessageA(extra_countermeasures,LB_RESETCONTENT,0,0);
    countermeasure_choice_count=0;
    add_countermeasure_choice(-1,T(NO_COUNTERMEASURE));
    for (i=0; i<D3_COUNTERMEASURE_TYPES; i++) {
        if (d3_supply_count(game,1,i)<0) continue;
        index=add_countermeasure_choice(i,d3_text(countermeasure_names[i]));
        if (index>=0 && active && active->type==5 && active->id==game->countermeasure_ids[i]) selection=index;
    }
    for (i=0; i<list->count; i++) {
        const D3Item *item=&list->items[i];
        for (j=0; j<D3_COUNTERMEASURE_TYPES; j++)
            if (item->type==5 && item->id==game->countermeasure_ids[j] && d3_supply_count(game,1,j)>=0) break;
        if (j!=D3_COUNTERMEASURE_TYPES) continue;
        index=add_countermeasure_choice(D3_COUNTERMEASURE_TYPES+i,inventory_name(item,id));
        add_inventory_row(extra_countermeasures,item);
        if (index>=0 && item==active) selection=index;
    }
    SendMessageA(countermeasure_active,CB_SETCURSEL,(WPARAM)selection,0);
}
static void load_countermeasures(void) {
    load_supply_counts(countermeasure_counts,1,D3_COUNTERMEASURE_TYPES);
    load_countermeasure_choices();
    refresh_countermeasures(0);
}
static void set_countermeasure_count(int i,int count) {
    char value[24];
    d3_format_u32(value,(D3U32)count);
    text(countermeasure_counts[i],value);
}
static void change_all_countermeasures(int mode) {
    int i;
    loading=1;
    for (i=0; i<D3_COUNTERMEASURE_TYPES; i++) {
        if (d3_supply_count(game,1,i)<0) continue;
        if (mode==0 || (mode==1 && !checked(countermeasure_owned[i]))) set_countermeasure_count(i,mode);
        if (mode==2 && checked(countermeasure_owned[i])) set_countermeasure_count(i,d3_countermeasure_types[i].maximum);
    }
    loading=0;
    refresh_countermeasures(1);
    changed();
}
static void select_countermeasure(void) {
    int selection=(int)SendMessageA(countermeasure_active,CB_GETCURSEL,0,0);
    int choice;
    if (selection<0) return;
    choice=countermeasure_choices[selection];
    if (choice<0) change_all_countermeasures(0);
    else if (!present_countermeasure(choice)) set_countermeasure_count(choice,1);
    changed();
}
static int read_countermeasure_selection(void) {
    int selection=(int)SendMessageA(countermeasure_active,CB_GETCURSEL,0,0);
    int choice;
    if (selection<0) return -1;
    choice=countermeasure_choices[selection];
    if (choice<0) return -1;
    if (choice<D3_COUNTERMEASURE_TYPES) return game->countermeasure_ids[choice];
    return game->countermeasures.items[choice-D3_COUNTERMEASURE_TYPES].type==5 ?
        game->countermeasures.items[choice-D3_COUNTERMEASURE_TYPES].id : -1;
}
static void refresh_ship_controls(void) {
    int i,standard_checked=0;
    D3U32 bit,permissions=d3_ship_permissions(game);
    for (i=0; i<D3_STANDARD_SHIPS; i++) {
        bit=d3_ship_permission_bit(game,d3_standard_ships[i]);
        EnableWindow(unlock_ships[i],bit!=0 && (prefer_black_pyro || !(permissions & bit)));
        if (checked(unlock_ships[i])) standard_checked=1;
    }
    bit=d3_ship_permission_bit(game,D3_BLACK_PYRO);
    EnableWindow(unlock_black_pyro,!prefer_black_pyro && bit!=0 && !(permissions & bit));
    EnableWindow(prefer_black_pyro_button,bit!=0 &&
        ((!prefer_black_pyro && !d3_prefers_black_pyro(game)) || standard_checked));
}
static void select_black_pyro(void) {
    int i;
    if (!d3_ship_permission_bit(game,D3_BLACK_PYRO)) return;
    prefer_black_pyro=1;
    for (i=0; i<D3_STANDARD_SHIPS; i++) check(unlock_ships[i],0);
    check(unlock_black_pyro,1);
    refresh_ship_controls();
    changed();
}
static void refresh_ship_labels(void) {
    int i;
    char name[64];
    for (i=0; i<D3_STANDARD_SHIPS; i++) {
        d3_string(name,sizeof(name),d3_standard_ships[i]);
        if (!d3_ship_permission_bit(game,d3_standard_ships[i])) d3_append(name,sizeof(name),T(MISSING_SUFFIX));
        text(unlock_ships[i],name);
    }
    d3_string(name,sizeof(name),D3_BLACK_PYRO);
    if (!d3_ship_permission_bit(game,D3_BLACK_PYRO)) d3_append(name,sizeof(name),T(MISSING_SUFFIX));
    text(unlock_black_pyro,name);
}
static void refresh_edit_notes(void) {
    int i,count;
    char value[24];
    for (i=0; i<D3_CARGO_TYPES; i++) {
        count=d3_supply_count(game,0,i);
        text(cargo_note[i],count>=0 ? "" : count==D3_SUPPLY_AMBIGUOUS ?
            T(SUPPLY_AMBIGUOUS) : T(SUPPLY_NO_DEFINITION));
    }
    for (i=0; i<D3_COUNTERMEASURE_TYPES; i++) {
        count=d3_supply_count(game,1,i);
        d3_format_u32(value,(D3U32)d3_countermeasure_types[i].maximum);
        text(countermeasure_limit[i],count>=0 ? value : count==D3_SUPPLY_AMBIGUOUS ?
            T(LIMIT_AMBIGUOUS) : count==D3_SUPPLY_NO_PICKUP ? T(LIMIT_NO_PICKUP) : T(LIMIT_NO_DEFINITION));
    }
    text(equipment_note,game->cooler_id<0 || game->converter_id<0 || game->quad_id<0 ||
        game->object.batteries!=21 ? T(EQUIPMENT_LOCKED) : "");
}

static int is_edit_note(HWND hwnd) {
    int i;
    if (!game) return 0;
    if (hwnd==guidebot_info) return !game->guidebot.offset;
    if (hwnd==equipment_note) return 1;
    for (i=0; i<D3_CARGO_TYPES; i++) if (hwnd==cargo_note[i]) return 1;
    for (i=0; i<D3_COUNTERMEASURE_TYPES; i++)
        if (hwnd==countermeasure_limit[i]) return d3_supply_count(game,1,i)<0;
    return 0;
}

static void load_inventory_values(void) {
    int i;
    D3U32 bit,permissions=d3_ship_permissions(game);
    load_supply_counts(cargo_counts,0,D3_CARGO_TYPES);
    load_countermeasures();
    for (i=0; i<D3_STANDARD_SHIPS; i++) {
        bit=d3_ship_permission_bit(game,d3_standard_ships[i]);
        check(unlock_ships[i],(permissions & bit)!=0);
    }
    bit=d3_ship_permission_bit(game,D3_BLACK_PYRO);
    check(unlock_black_pyro,(permissions & bit)!=0);
    refresh_ship_labels();
    prefer_black_pyro=0;
    refresh_ship_controls();
    SendMessageA(saved_inventory,LB_RESETCONTENT,0,0);
    for (i=0; i<game->inventory.count; i++) add_inventory_row(saved_inventory,&game->inventory.items[i]);
    if (!game->inventory.count)
        SendMessageA(saved_inventory,LB_ADDSTRING,0,(LPARAM)T(INVENTORY_EMPTY));
}
static void refresh_guidebot_text(void) {
    const D3GuideBot *bot=&game->guidebot;
    char value[48],line[112];
    const char *info;
    switch (game->bot_status) {
    case D3_BOT_AVAILABLE: info=T(BOT_INFO);break;
    case D3_BOT_NO_DEFINITION: info=T(BOT_NO_DEFINITION);break;
    case D3_BOT_NO_SCRIPT: info=T(BOT_NO_SCRIPT);break;
    case D3_BOT_MULTIPLE: info=T(BOT_MULTIPLE);break;
    default: info=T(BOT_UNVERIFIED);break;
    }
    text(guidebot_info,info);
    line[0]=0;
    if (bot->offset) {
        d3_format_float(value,bot->shields);
        d3_string(line,sizeof(line),T(BOT_SHIELDS));d3_append(line,sizeof(line),value);
    }
    text(guidebot_shield,line);
}
static void load_guidebot_values(void) {
    const D3GuideBot *bot=&game->guidebot;
    int i,available=bot->offset!=0;
    char value[24];
    refresh_guidebot_text();
    text(guidebot_name,bot->name);
    EnableWindow(guidebot_name,available);
    check(guidebot_chatter,bot->chatter);
    EnableWindow(guidebot_chatter,available);
    for (i=0; i<D3_GUIDEBOT_POWERUPS; i++) {
        d3_format_u32(value,bot->counts[i]);
        text(guidebot_supplies[i],available ? value : "-");
        EnableWindow(guidebot_supplies[i],available);
        EnableWindow(guidebot_max[i],available);
    }
    EnableWindow(guidebot_clear,available);
    EnableWindow(guidebot_select_all,available);
    EnableWindow(guidebot_fill_owned,available);
}
static void change_guidebot_supplies(int command) {
    char input[24], value[24];
    int i,modified=0;
    if (!game->guidebot.offset) return;
    d3_format_u32(value,command==ID_GUIDEBOT_CLEAR ? 0 :
        command==ID_GUIDEBOT_SELECT_ALL ? 1 : D3_GUIDEBOT_MAX_COUNT);
    loading=1;
    for (i=0; i<D3_GUIDEBOT_POWERUPS; i++) {
        get_text(guidebot_supplies[i],input,sizeof(input));
        if (d3_string_equal(input,value)) continue;
        if (command!=ID_GUIDEBOT_CLEAR) {
            D3I32 count;
            int has_stock=d3_integer(input,1,INT_MAX,&count);
            if (command==ID_GUIDEBOT_SELECT_ALL ? has_stock : !has_stock) continue;
        }
        text(guidebot_supplies[i],value);
        modified=1;
    }
    loading=0;
    if (modified) changed();
}
static int visible_rooms(void) {
    int i,visible=0;
    for (i=0; i<=game->highest_room; i++) if (game->data[game->map+i]) visible++;
    return visible;
}
static void refresh_map(int load_state) {
    char line[192];
    int visible=visible_rooms(),total=game->highest_room+1;
    d3_string(line,sizeof(line),T(MAP_PREFIX));
    append_number(line,sizeof(line),(D3U32)visible);
    d3_append(line,sizeof(line),T(OF));
    append_number(line,sizeof(line),(D3U32)total);
    d3_append(line,sizeof(line),T(ROOM_SUFFIX));
    if (visible<total) d3_append(line,sizeof(line),T(MAP_CHECK_HINT));
    text(map_info,line);
    if (load_state) {
        check(full_map,visible==total);
        EnableWindow(full_map,visible<total);
    }
}
static void refresh_review_text(void) {
    char report[1400];
    file_report(report,sizeof(report));
    d3_append(report,sizeof(report),"\r\n");
    d3_append(report,sizeof(report),dirty ? T(DIRTY) : T(NO_CHANGES));
    text(review,report);
}
static void load_values(void){
    D3Options o;int i,has_second=0;char n[48];
    if(!game)return;loading=1;enable_controls();d3_current(game,&o);
    d3_format_input(n,o.energy);text(energy,n);
    d3_format_input(n,o.shields);text(shields,n);
    d3_format_input(n,o.afterburner);text(afterburner,n);
    refresh_player_inputs(0);
    d3_format_u32(n,(D3U32)o.lives);text(lives,n);d3_format_i32(n,o.score);text(score,n);
    check(god,d3_god(game));check(cloak,d3_cloak(game));check(cooler,d3_has_item(game,game->cooler_id));check(converter,d3_has_item(game,game->converter_id));check(quad,d3_quad(game));
    check(rapid_fire,d3_rapid_fire(game));
    EnableWindow(cooler,game->cooler_id>=0);EnableWindow(converter,game->converter_id>=0);EnableWindow(quad,game->quad_id>=0 && game->object.batteries==21);
    load_inventory_values();
    refresh_edit_notes();
    load_guidebot_values();
    for(i=0;i<20;i++){check(owned[i],o.owned[i]);d3_format_u32(n,o.ammo[i]);text(ammo[i],n);if(i>=10 && o.owned[i])has_second=1;}
    saved_secondary_primary=o.primary>=10?o.primary:-1;
    SendMessageA(primary,CB_SETCURSEL,saved_secondary_primary<0?(WPARAM)o.primary:(WPARAM)-1,0);
    SendMessageA(secondary,CB_SETCURSEL,has_second?(WPARAM)(o.secondary-9):0,0);
    god_request=cloak_request=rapid_fire_request=cooler_request=converter_request=quad_request=-1;
    refresh_effect_timers();
    refresh_map(1);
    show_save_header(0);
    dirty=0;refresh_review_text();SetWindowTextA(main_window,"Descent 3 Savegame Editor - Windows 98");refresh_weapons(0);loading=0;
}
static int load_path(HWND owner,const char *path,int backup) {
    D3Buffer bytes;
    D3Game *parsed;
    const char *error;
    char full[D3_PATH];
    DWORD n=GetFullPathNameA(path,D3_PATH,full,0);
    int first_save=game==0;
    if(!n || n>=D3_PATH) {show_error(owner,T(INVALID_PATH));return 0;}
    if(!d3_read_file(full,&bytes,&error)) {show_error(owner,error);return 0;}
    parsed=d3_alloc(sizeof(*parsed));
    if(!parsed) {
        d3_free(bytes.data);
        show_error(owner,T(OUT_OF_MEMORY));
        return 0;
    }
    if(!d3_parse(parsed,bytes.data,bytes.size)) {
        show_error(owner,parsed->error);
        d3_free(parsed);
        d3_free(bytes.data);
        return 0;
    }

    d3_free(game);
    d3_free(opened.data);
    game=parsed;
    opened=bytes;
    inspecting_backup=backup;
    d3_string(opened_path,sizeof(opened_path),full);
    d3_sha256(bytes.data,bytes.size,original_hash);
    load_values();
    if(first_save || (owner!=main_window && (active_page==HELP_PAGE || active_page==MOD_PAGE)))
        select_page(PLAYER_PAGE);
    set_status(backup?T(BACKUP_COPY_ONLY):T(LOADED));
    return 1;
}
static int dialog_path(char path[260],int mode,const char *title,const char *filter){
    char start[D3_PATH];
    OPENFILENAMEA ofn;BOOL ok;d3_zero(&ofn,sizeof(ofn));
    if(mode==LIMITS_DIALOG) {
        d3_game_data_folder(start);
        if(*start) ofn.lpstrInitialDir=start;
        mode=OPEN_DIALOG;
    }
    /* Win9x-compatible v4 layout; newer headers have a larger structure. */
    ofn.lStructSize=76;ofn.hwndOwner=main_window;ofn.lpstrFile=path;ofn.nMaxFile=260;ofn.lpstrFilter=filter;ofn.nFilterIndex=1;ofn.lpstrTitle=title;
    ofn.Flags=OFN_EXPLORER|OFN_PATHMUSTEXIST|OFN_NOCHANGEDIR;
    if(mode==OPEN_DIALOG)
        ofn.Flags|=OFN_FILEMUSTEXIST;
    else if(mode==SAVE_DIALOG)
        ofn.Flags|=OFN_OVERWRITEPROMPT;
    else
        ofn.lpstrDefExt="gam";
    ok=mode==OPEN_DIALOG?GetOpenFileNameA(&ofn):GetSaveFileNameA(&ofn);
    if(!ok && CommDlgExtendedError())error_box(T(DIALOG_FAILED));return ok!=0;
}
static void choose_open(void) {
    char path[D3_PATH]="";
    if(dialog_path(path,OPEN_DIALOG,T(OPEN_TITLE),T(OPEN_FILTER)) && (!dirty || d3_confirm_discard(main_window)))
        load_path(main_window,path,0);
}
static int read_float(HWND field,float *value) {
    float parsed;
    char draft[64];
    get_text(field,draft,sizeof(draft));
    if (!d3_player_number(draft,field==afterburner,&parsed)) return 0;
    if (parsed!=*value) *value=parsed;
    return 1;
}
static int read_supply_counts(HWND *inputs,int countermeasure,const D3Supply *items,int size,int *counts) {
    int i,current,maximum;
    D3I32 value;
    char input[24];
    for (i=0; i<size; i++) {
        current=d3_supply_count(game,countermeasure,i);
        if (current<0) continue;
        maximum=current>items[i].maximum ? current : items[i].maximum;
        get_text(inputs[i],input,sizeof(input));
        if (!d3_integer(input,0,maximum,&value)) return 0;
        if (value!=current) counts[i]=value;
    }
    return 1;
}
static int read_options(D3Options *o){
    char s[64];D3I32 n;D3U32 bit;int i;d3_current(game,o);
    if(!read_float(energy,&o->energy) || !read_float(shields,&o->shields) || !read_float(afterburner,&o->afterburner))return 0;
    get_text(lives,s,64);if(!d3_integer(s,0,255,&n))return 0;o->lives=n;get_text(score,s,64);if(!d3_integer(s,(-2147483647-1),2147483647,&n))return 0;o->score=n;
    for(i=0;i<20;i++){o->owned[i]=(D3U8)checked(owned[i]);get_text(ammo[i],s,64);if(!d3_integer(s,0,65535,&n))return 0;o->ammo[i]=(D3U16)n;}
    if (!read_supply_counts(cargo_counts,0,d3_cargo_items,D3_CARGO_TYPES,o->cargo_counts) ||
        !read_supply_counts(countermeasure_counts,1,d3_countermeasure_types,D3_COUNTERMEASURE_TYPES,o->countermeasure_counts)) return 0;
    i=read_countermeasure_selection();
    if (game->countermeasures.count==0 || game->countermeasures.items[game->countermeasures.selected].type!=5 ||
        game->countermeasures.items[game->countermeasures.selected].id!=i) o->active_countermeasure_weapon_id=i;
    o->prefer_black_pyro=(D3U8)prefer_black_pyro;
    for (i=0; i<D3_STANDARD_SHIPS; i++) {
        bit=d3_ship_permission_bit(game,d3_standard_ships[i]);
        o->unlock_ships[i]=(D3U8)(bit!=0 && (prefer_black_pyro || !(d3_ship_permissions(game) & bit)) && checked(unlock_ships[i]));
    }
    bit=d3_ship_permission_bit(game,D3_BLACK_PYRO);
    o->unlock_black_pyro=(D3U8)(!o->prefer_black_pyro && bit!=0 && !(d3_ship_permissions(game) & bit) && checked(unlock_black_pyro));
    if (game->guidebot.offset) {
        get_text(guidebot_name,o->guidebot_name,sizeof(o->guidebot_name));
        o->rename_guidebot=!d3_string_equal(o->guidebot_name,game->guidebot.name);
        if (checked(guidebot_chatter)!=game->guidebot.chatter) o->guidebot_chatter=checked(guidebot_chatter);
        for (i=0; i<D3_GUIDEBOT_POWERUPS; i++) {
            get_text(guidebot_supplies[i],s,sizeof(s));
            if (!d3_integer(s,0,D3_GUIDEBOT_MAX_COUNT,&n)) return 0;
            if (n!=game->guidebot.counts[i]) o->guidebot_counts[i]=n;
        }
    }
    o->primary=(int)SendMessageA(primary,CB_GETCURSEL,0,0);
    if(o->primary<0) o->primary=saved_secondary_primary;
    i=(int)SendMessageA(secondary,CB_GETCURSEL,0,0);
    if(i>0) o->secondary=i+9;
    o->rapid_fire=rapid_fire_request;
    o->god=god_request;o->cloak=cloak_request;o->cooler=cooler_request;o->converter=converter_request;o->quad=quad_request;
    o->reveal_map=checked(full_map) && visible_rooms()<game->highest_room+1;
    return 1;
}
static void report_supply_counts(char *report,D3U32 size,const int *counts,int countermeasures) {
    int i,length=countermeasures ? D3_COUNTERMEASURE_TYPES : D3_CARGO_TYPES;
    for (i=0; i<length; i++) {
        if (counts[i]<0) continue;
        const char *name=countermeasures ? d3_text(countermeasure_names[i]) : d3_cargo_items[i].name;
        d3_append(report,size,name);d3_append(report,size,": ");
        append_number(report,size,(D3U32)counts[i]);d3_append(report,size,"\r\n");
    }
}
static int build_output(D3Buffer *out,D3Options *requested){
    D3Options o;char s[4096],n[48];int i;
    if(!game)return 0;
    if (first_invalid_player()) {
        select_page(PLAYER_PAGE);
        SetFocus(first_invalid_player());
        return 0;
    }
    if(!read_options(&o)){error_box(T(INVALID_NUMBER));return 0;}
    if(!d3_edit(game,&o,out)){error_box(game->error);return 0;}
    if(requested)d3_copy(requested,&o,sizeof(o));
    file_report(s,4096);d3_append(s,4096,T(VERIFIED_HEADING));append_number(s,4096,game->size);d3_append(s,4096," -> ");append_number(s,4096,out->size);d3_append(s,4096,T(SIZE_SUFFIX));
    if(out->size==game->size && d3_equal(out->data,game->data,out->size))d3_append(s,4096,T(IDENTICAL));
    else{
        d3_append(s,4096,T(ENERGY_PREFIX));d3_format_float(n,o.energy);d3_append(s,4096,n);d3_append(s,4096,T(SHIELD_PREFIX));d3_format_float(n,o.shields);d3_append(s,4096,n);d3_append(s,4096,"\r\n");
        for(i=0;i<20;i++)if(o.owned[i]){d3_append(s,4096,d3_text(weapon_names[i]));d3_append(s,4096,": ");append_number(s,4096,o.ammo[i]);d3_append(s,4096,"\r\n");}
        if(o.god>=0)d3_append(s,4096,o.god?T(GOD_LONG):T(GOD_OFF));
        if(o.cloak>=0)d3_append(s,4096,o.cloak?T(CLOAK_LONG):T(CLOAK_OFF));
        if(o.rapid_fire>=0)d3_append(s,4096,o.rapid_fire?T(RAPID_FIRE_ON):T(RAPID_FIRE_OFF));
        if(o.cooler>=0)d3_append(s,4096,o.cooler?T(COOLER_ADD):T(COOLER_REMOVE));
        if(o.converter>=0)d3_append(s,4096,o.converter?T(CONVERTER_ADD):T(CONVERTER_REMOVE));
        if(o.quad>=0)d3_append(s,4096,o.quad?T(QUAD_ON):T(QUAD_OFF));if(o.reveal_map)d3_append(s,4096,T(MAP_REVEALED));
        report_supply_counts(s,sizeof(s),o.cargo_counts,0);
        report_supply_counts(s,sizeof(s),o.countermeasure_counts,1);
        if (o.active_countermeasure_weapon_id>=0) {
            SendMessageA(countermeasure_active,WM_GETTEXT,sizeof(n),(LPARAM)n);
            d3_append(s,sizeof(s),T(ACTIVE_COUNTERMEASURE_REPORT));d3_append(s,sizeof(s),n);d3_append(s,sizeof(s),"\r\n");
        }
        for (i=0; i<D3_STANDARD_SHIPS; i++) {
            if (!o.unlock_ships[i]) continue;
            d3_append(s,sizeof(s),d3_standard_ships[i]);d3_append(s,sizeof(s),T(UNLOCK_SHIP_SUFFIX));
        }
        if (o.prefer_black_pyro) d3_append(s,sizeof(s),T(RESET_PERMISSIONS));
        else if (o.unlock_black_pyro) d3_append(s,sizeof(s),T(UNLOCK_BLACK_PYRO));
        if (o.rename_guidebot || o.guidebot_chatter>=0) d3_append(s,sizeof(s),T(EDIT_BOT_PROPERTIES));
        for (i=0; i<D3_GUIDEBOT_POWERUPS; i++) {
            if (o.guidebot_counts[i]<0) continue;
            d3_append(s,sizeof(s),T(EDIT_BOT_SUPPLIES));
            break;
        }
    }
    d3_append(s,4096,T(OUTPUT_REREAD));text(review,s);set_status(T(VERIFIED));return 1;
}
static void save_game(int copy){
    char path[260],s[900];D3Buffer out;D3WriteReport report;
    D3Options requested;
    if(!build_output(&out,&requested))return;d3_string(path,260,opened_path);
    if(copy){d3_append(path,260,".edited");if(!dialog_path(path,1,T(COPY_TITLE),T(ALL_FILES_FILTER))){d3_free(out.data);return;}}
    if(inspecting_backup && !lstrcmpiA(path,opened_path)) {
        d3_free(out.data);
        error_box(T(BACKUP_COPY_ONLY));
        return;
    }
    if(!d3_write_file(opened_path,original_hash,path,game,&requested,&out,&report)){
        d3_string(s,900,report.error);if(report.recovery[0]){d3_append(s,900,"\r\nOriginal-Backup: ");d3_append(s,900,report.recovery);}error_box(s);d3_free(out.data);return;
    }
    /* Install the already validated output snapshot without discarding edits. */
    inspecting_backup=0;
    d3_free(opened.data);opened=out;d3_parse(game,opened.data,opened.size);d3_string(opened_path,260,path);d3_sha256(opened.data,opened.size,original_hash);load_values();
    d3_string(s,900,T(SAVED));if(report.backup[0]){d3_append(s,900," Backup: ");d3_append(s,900,report.backup);}set_status(s);
}
static void choose_limits(void){
    char path[D3_PATH],folder[D3_PATH];
    D3U16 parsed[21];
    const char *error;
    if(!game) return;
    path[0]=0;
    if(!dialog_path(path,LIMITS_DIALOG,T(LIMITS_TITLE),T(GAME_DATA_FILTER))) return;
    if(!d3_load_limits_file(path,d3_ship(game),parsed,&error)) {
        error_box(error);
        return;
    }
    d3_parent_folder(path,folder);
    d3_remember_game_data(folder);
    d3_copy(caps,parsed,sizeof(parsed));
    d3_string(caps_ship,sizeof(caps_ship),d3_ship(game));
    caps_loaded=1;
    refresh_weapons(0);
    set_status(T(LIMITS_LOADED));
}

static int read_mod_energy(float *cost,int *keep_costs) {
    char value[48],*start=value;
    int i;
    get_text(mod_energy,value,sizeof(value));
    while (*start==' ' || *start=='\t') start++;
    *keep_costs=mod_mixed_energy && !*start;
    *cost=20;
    if (*keep_costs) return 1;
    for (i=0;i<D3_MOD_SHIPS;i++)
        if (mod_choices[i].weapon>=10) return d3_parse_laser_energy(start,cost);
    return 1;
}

static void refresh_mod_energy(void) {
    float cost;
    int keep_costs;
    int invalid=mod_game_folder[0] && !read_mod_energy(&cost,&keep_costs);
    if (invalid==mod_energy_invalid) return;
    mod_energy_invalid=invalid;
    InvalidateRect(mod_energy,0,TRUE);
    show_input_warning();
}

static void load_mod_configuration(const D3ModChoice choices[D3_MOD_SHIPS]) {
    float energy=0;
    char value[48];
    int i,new_mod=1;

    mod_mixed_energy=0;
    for(i=0;i<D3_MOD_SHIPS;i++) {
        if(choices[i].weapon>=0) {
            new_mod=0;
            break;
        }
    }
    for(i=0;i<D3_MOD_SHIPS;i++) {
        mod_choices[i]=choices[i];
        if(choices[i].weapon<0) mod_choices[i].use_secondary_firing_sound=new_mod;
        if(choices[i].energy>0) {
            if(energy>0 && energy!=choices[i].energy)
                mod_mixed_energy=1;
            energy=choices[i].energy;
        }
    }

    d3_format_input(value,energy>0?energy:20);
    text(mod_energy,mod_mixed_energy?"":value);
}

static void show_mod_firing_sound_options(const D3ModChoice choices[D3_MOD_SHIPS],int offer_upgrade) {
    char ships[128]="",question[600];
    int i,recognized=0;

    for(i=0;i<D3_MOD_SHIPS;i++) {
        recognized|=choices[i].use_secondary_firing_sound;
        if(choices[i].can_enable_secondary_firing_sound) {
            if(*ships)
                d3_append(ships,sizeof(ships),", ");
            d3_append(ships,sizeof(ships),d3_mod_ship_name(i));
        }
    }
    if(!*ships) {
        set_status(recognized?T(MOD_SOUND_RECOGNIZED):T(MOD_SETTINGS_LOADED));
        return;
    }

    set_status(T(MOD_SOUND_AVAILABLE));
    if(!offer_upgrade)
        return;

    d3_string(question,sizeof(question),T(MOD_SOUND_OFFER_PREFIX));
    d3_append(question,sizeof(question),ships);
    d3_append(question,sizeof(question),T(MOD_SOUND_OFFER_DETAILS));
    if(MessageBoxA(main_window,question,T(MOD_TAB),MB_YESNO|MB_ICONQUESTION|MB_DEFBUTTON2)!=IDYES)
        return;

    for(i=0;i<D3_MOD_SHIPS;i++)
        if(choices[i].can_enable_secondary_firing_sound)
            mod_choices[i].use_secondary_firing_sound=1;
    set_status(T(MOD_SOUND_PREPARED));
}

/* Order rows by weapon slot as on the weapon tabs. The first two fields
 * are indices into D3ModChoice.salvo_costs, independent of row order. */
static const struct { int pair,four,slot; } salvo_options[SALVO_ROWS]={
    {15,-1,1},{10,-1,2},{17,-1,3},{14,-1,4},{16,-1,5},{6,-1,7},{0,-1,9},
    {2,5,10},{1,7,11},{3,8,15},{4,9,17}
};
static const D3Text microwave_names[]={D3_TEXT_MOD_PYRO_MICROWAVE,D3_TEXT_MOD_PHOENIX_MICROWAVE,
                                      D3_TEXT_MOD_MAGNUM_MICROWAVE,D3_TEXT_MOD_BLACK_MICROWAVE};
static const D3Text microwave_defaults[]={D3_TEXT_MOD_ORIGINAL_PYRO,D3_TEXT_MOD_ORIGINAL_PHOENIX,
                                          D3_TEXT_MOD_ORIGINAL_MAGNUM,D3_TEXT_MOD_ORIGINAL_BLACK};

static void append_pattern_name(char *label,D3U32 size,int mode) {
    int i;
    switch(mode) {
    case D3_TRIPLE_OMEGA: d3_append(label,size,T(MOD_OMEGA)); return;
    case D3_TRIPLE_NAPALM: d3_append(label,size,T(MOD_TRIPLE_NAPALM)); return;
    case D3_TRIPLE_FUSION: d3_append(label,size,T(MOD_TRIPLE_FUSION)); return;
    case D3_DOUBLE_VAUSS: d3_append(label,size,T(MOD_DOUBLE_VAUSS)); return;
    case D3_MAGNUM_SUPER: d3_append(label,size,T(MOD_MAGNUM_SUPER)); return;
    case D3_BLACK_PLASMA: d3_append(label,size,T(MOD_BLACK_PLASMA)); return;
    }
    for(i=0;i<D3_MOD_SHIPS;i++) if(mode==(D3_PYRO_MICROWAVE<<i)) {
        d3_append(label,size,T(WEAPON_MICROWAVE));
        d3_append(label,size," - ");
        d3_append(label,size,d3_text(microwave_names[i]));
        return;
    }
    for (i=0; i<SALVO_ROWS; i++) {
        int slot=salvo_options[i].slot,pair=1<<salvo_options[i].pair;
        int four=salvo_options[i].four<0 ? 0 : 1<<salvo_options[i].four;
        if (slot<10 || !(mode & (pair | four))) continue;
        d3_append(label,size,mode==pair ? "2 \xD7 " : "4 \xD7 ");
        d3_append(label,size,d3_text(weapon_names[slot]));
        return;
    }
}

static void refresh_mod_summary(int ship) {
    const D3ModChoice *choice=&mod_choices[ship];
    char summary[256]="";
    int i,count=0;
    if (choice->weapon>=10 && choice->weapon<D3_WEAPON_COUNT) {
        d3_string(summary,sizeof(summary),"Laser > ");
        d3_append(summary,sizeof(summary),d3_text(weapon_names[choice->weapon]));
        if (choice->quad_without_upgrade) d3_append(summary,sizeof(summary)," \xB7 Quad");
        if (choice->use_secondary_firing_sound) {
            d3_append(summary,sizeof(summary)," \xB7 ");
            d3_append(summary,sizeof(summary),T(MOD_USE_SECONDARY_FIRING_SOUND));
        }
    }
    for (i=0; i<D3_SALVO_COUNT; i++) if (choice->salvos & (1<<i)) count++;
    if (count || mod_imported_salvos[ship]) {
        if (*summary) d3_append(summary,sizeof(summary)," \xB7 ");
        if (count==1) append_pattern_name(summary,sizeof(summary),choice->salvos);
        else if (count>1) {
            append_number(summary,sizeof(summary),count);
            d3_append(summary,sizeof(summary),T(MOD_MANY_PATTERNS));
        } else d3_append(summary,sizeof(summary),T(MOD_ORIGINAL_PATTERNS));
    }
    text(mod_summary[ship],*summary ? summary : T(MOD_NO_CHANGES));
}

/* Keep one draft cost per choice, including while switching between
 * different ship cycles in the same drop-down. */
typedef struct { int selected,count,indices[1+D3_MOD_SHIPS],invalid; } SalvoRow;
static int salvo_ship;
static SalvoRow salvo_row[SALVO_ROWS];
static char salvo_draft[D3_SALVO_COUNT][48];

static void add_pattern_choice(HWND combo,SalvoRow *entry,const char *label,int index) {
    SendMessageA(combo,CB_ADDSTRING,0,(LPARAM)label);
    entry->indices[entry->count++]=index;
}

static void select_salvo_width(HWND dialog,int row) {
    SalvoRow *entry=&salvo_row[row];
    int id=IDC_SALVO_FIRST+SALVO_CONTROLS*row;
    HWND input=GetDlgItem(dialog,id+3);
    int width=(int)SendMessageA(GetDlgItem(dialog,id+2),CB_GETCURSEL,0,0);
    char original[48]="1";
    if (width<0 || width>=entry->count) return;
    if (entry->selected>=0) get_text(input,salvo_draft[entry->selected],sizeof(salvo_draft[0]));
    if (salvo_options[row].slot==2) d3_format_input(original,mod_info[salvo_ship].original_microwave_cost);
    entry->selected=entry->indices[width];
    text(input,entry->selected<0 ? original : salvo_draft[entry->selected]);
    EnableWindow(input,entry->selected>=0);
}

static void refresh_laser_preview(HWND dialog) {
    int index=(int)SendMessageA(GetDlgItem(dialog,IDC_LASER_PROJECTILE),CB_GETCURSEL,0,0);
    int active=index>0 && index<=D3_SECONDARY_WEAPON_COUNT;
    EnableWindow(GetDlgItem(dialog,IDC_LASER_QUAD),active);
    EnableWindow(GetDlgItem(dialog,IDC_LASER_SOUND),active);
    text(GetDlgItem(dialog,IDC_LASER_SOUND_NAME),active ? mod_info[salvo_ship].names[index-1] : "");
}

static void setup_laser_controls(HWND dialog,const D3ModChoice *choice) {
    HWND combo=GetDlgItem(dialog,IDC_LASER_PROJECTILE);
    int i;
    text(GetDlgItem(dialog,IDC_LASER_GROUP),T(MOD_LASER));
    text(GetDlgItem(dialog,IDC_LASER_QUAD),T(MOD_QUAD_WITHOUT_UPGRADE));
    text(GetDlgItem(dialog,IDC_LASER_SOUND),T(MOD_USE_SECONDARY_FIRING_SOUND));
    SendMessageA(combo,CB_ADDSTRING,0,(LPARAM)T(MOD_KEEP_LASER));
    for (i=10; i<D3_WEAPON_COUNT; i++)
        SendMessageA(combo,CB_ADDSTRING,0,(LPARAM)d3_text(weapon_names[i]));
    SendMessageA(combo,CB_SETCURSEL,choice->weapon<10 ? 0 : choice->weapon-9,0);
    check(GetDlgItem(dialog,IDC_LASER_QUAD),choice->quad_without_upgrade);
    check(GetDlgItem(dialog,IDC_LASER_SOUND),choice->use_secondary_firing_sound);
    refresh_laser_preview(dialog);
}

/* With a Laser-only template, put the footer directly below the explanation. */
static void compact_ship_dialog(HWND dialog) {
    static const int footer[]={IDC_SALVO_HINT,IDOK,IDCANCEL};
    RECT notice,hint,rect;
    int i,delta;
    GetWindowRect(GetDlgItem(dialog,IDC_NO_PATTERNS),&notice);
    GetWindowRect(GetDlgItem(dialog,IDC_SALVO_HINT),&hint);
    delta=hint.top-notice.bottom-8;
    if (delta<=0) return;
    for (i=0; i<3; i++) {
        HWND item=GetDlgItem(dialog,footer[i]);
        GetWindowRect(item,&rect);
        MapWindowPoints(0,dialog,(POINT *)&rect,2);
        SetWindowPos(item,0,rect.left,rect.top-delta,0,0,SWP_NOSIZE|SWP_NOACTIVATE|SWP_NOZORDER);
    }
    GetWindowRect(dialog,&rect);
    SetWindowPos(dialog,0,rect.left,rect.top+delta/2,rect.right-rect.left,rect.bottom-rect.top-delta,
                 SWP_NOACTIVATE|SWP_NOZORDER);
}

static void setup_ship_dialog(HWND dialog) {
    const D3ModInfo *info=&mod_info[salvo_ship];
    const D3ModChoice *choice=&mod_choices[salvo_ship];
    const int primary=D3_ENERGY_PATTERNS | D3_TRIPLE_NAPALM | D3_DOUBLE_VAUSS;
    int i,id,visible=info->available | info->built_in,selected=choice->salvos;
    text(dialog,T(MOD_SHIP_TITLE));
    text(GetDlgItem(dialog,IDC_SALVO_SHIP),d3_mod_ship_name(salvo_ship));
    setup_laser_controls(dialog,choice);
    text(GetDlgItem(dialog,IDC_SALVO_PRIMARY),T(PRIMARY_TAB));
    text(GetDlgItem(dialog,IDC_SALVO_SECONDARY),T(SECONDARY_TAB));
    text(GetDlgItem(dialog,IDC_SALVO_COST),T(MOD_COST_LABEL));
    text(GetDlgItem(dialog,IDC_SALVO_SECONDARY_COST),T(MOD_COST_LABEL));
    text(GetDlgItem(dialog,IDCANCEL),T(MOD_CANCEL));
    if (!(visible & primary)) {
        ShowWindow(GetDlgItem(dialog,IDC_SALVO_PRIMARY),SW_HIDE);
        ShowWindow(GetDlgItem(dialog,IDC_SALVO_COST),SW_HIDE);
    }
    if (!(visible & ~primary)) {
        ShowWindow(GetDlgItem(dialog,IDC_SALVO_SECONDARY),SW_HIDE);
        ShowWindow(GetDlgItem(dialog,IDC_SALVO_SECONDARY_COST),SW_HIDE);
    }
    if (visible) ShowWindow(GetDlgItem(dialog,IDC_NO_PATTERNS),SW_HIDE);
    else {
        text(GetDlgItem(dialog,IDC_NO_PATTERNS),T(MOD_NO_PATTERNS));
        compact_ship_dialog(dialog);
    }
    for (i=0; i<D3_SALVO_COUNT; i++)
        if (visible & (1<<i)) d3_format_input(salvo_draft[i],choice->salvo_costs[i]);
    for (i=0; i<SALVO_ROWS; i++) {
        int pair=1<<salvo_options[i].pair,four=salvo_options[i].four<0 ? 0 : 1<<salvo_options[i].four;
        int slot=salvo_options[i].slot;
        SalvoRow *entry;
        HWND toggle,combo,input;
        id=IDC_SALVO_FIRST+SALVO_CONTROLS*i;
        entry=&salvo_row[i];
        entry->count=0;
        entry->invalid=0;
        if (!(visible & (slot==2 ? D3_MICROWAVES : (pair | four)))) {
            int j;
            entry->selected=-1;
            for (j=0; j<SALVO_CONTROLS; j++) ShowWindow(GetDlgItem(dialog,id+j),SW_HIDE);
            continue;
        }
        entry->selected=-1;
        toggle=GetDlgItem(dialog,id);
        combo=GetDlgItem(dialog,id+2);
        input=GetDlgItem(dialog,id+3);
        SendMessageA(input,EM_LIMITTEXT,40,0);
        text(GetDlgItem(dialog,id+4),(pair & D3_ENERGY_PATTERNS) ? T(MOD_ENERGY_UNIT) : T(MOD_AMMO_UNIT));
        if ((slot==2 && (info->available & D3_MICROWAVES)) ||
            ((info->available & pair) && (info->available & four))) {
            int j,selection=0;
            ShowWindow(toggle,SW_HIDE);
            text(GetDlgItem(dialog,id+1),d3_text(weapon_names[slot]));
            if (slot==2) {
                add_pattern_choice(combo,entry,d3_text(microwave_defaults[salvo_ship]),-1);
                for(j=0;j<D3_MOD_SHIPS;j++) if(info->available & (D3_PYRO_MICROWAVE<<j))
                    add_pattern_choice(combo,entry,d3_text(microwave_names[j]),salvo_options[i].pair+j);
            } else {
                add_pattern_choice(combo,entry,T(MOD_SINGLE),-1);
                add_pattern_choice(combo,entry,"2 \xD7",salvo_options[i].pair);
                add_pattern_choice(combo,entry,slot==10 ? "4 \xD7" : T(MOD_FOUR_EXPERIMENTAL),salvo_options[i].four);
            }
            for(j=1;j<entry->count;j++) if(selected & (1<<entry->indices[j])) selection=j;
            SendMessageA(combo,CB_SETCURSEL,selection,0);
            select_salvo_width(dialog,i);
        } else {
            char label[100];
            int index=(visible & pair) ? salvo_options[i].pair : salvo_options[i].four;
            if(slot==2) {
                index=salvo_options[i].pair;
                while(!(visible & (1<<index))) index++;
            }
            int mode=1<<index,built_in=info->built_in & mode;
            entry->selected=index;
            ShowWindow(GetDlgItem(dialog,id+1),SW_HIDE);
            ShowWindow(combo,SW_HIDE);
            label[0]=0;
            append_pattern_name(label,sizeof(label),mode);
            if (built_in) d3_append(label,sizeof(label),T(MOD_BUILT_IN));
            text(toggle,label);
            check(toggle,built_in || (selected & mode));
            EnableWindow(toggle,!built_in);
            text(input,salvo_draft[index]);
            EnableWindow(input,!built_in && checked(toggle));
        }
    }
}

/* Live feedback and OK must agree, including after a width or checkbox change. */
static int read_ship_costs(HWND dialog,D3ModChoice *draft) {
    HWND first=0;
    char warning[256]="";
    int i;
    if (draft) draft->salvos=0;
    for (i=0; i<SALVO_ROWS; i++) {
        SalvoRow *row=&salvo_row[i];
        int id=IDC_SALVO_FIRST+SALVO_CONTROLS*i,index=row->selected;
        int mode=index<0 ? 0 : 1<<index,invalid=0;
        HWND input=GetDlgItem(dialog,id+3);
        if ((mod_info[salvo_ship].available & mode) && (row->count || checked(GetDlgItem(dialog,id)))) {
            char value[48];
            float cost;
            get_text(input,value,sizeof(value));
            invalid=!d3_parse_salvo_cost(mode,value,&cost);
            if (invalid && !first) {
                first=input;
                append_pattern_name(warning,sizeof(warning),mode);
                d3_append(warning,sizeof(warning)," - ");
                d3_append(warning,sizeof(warning),(mode & D3_ENERGY_PATTERNS) ? T(MOD_BAD_ENERGY_COST) : T(MOD_BAD_AMMO_COST));
            }
            if (draft && !invalid) {
                draft->salvos|=mode;
                draft->salvo_costs[index]=cost;
            }
        }
        if (row->invalid!=invalid) {
            row->invalid=invalid;
            InvalidateRect(input,0,TRUE);
        }
    }
    text(GetDlgItem(dialog,IDC_SALVO_HINT),first ? warning : T(MOD_COST_HINT));
    if (first && draft) SendMessageA(dialog,WM_NEXTDLGCTL,(WPARAM)first,TRUE);
    return !first;
}

static int apply_ship_dialog(HWND dialog) {
    D3ModChoice draft=mod_choices[salvo_ship];
    int selection=(int)SendMessageA(GetDlgItem(dialog,IDC_LASER_PROJECTILE),CB_GETCURSEL,0,0);
    if (selection<0 || selection>D3_SECONDARY_WEAPON_COUNT || !read_ship_costs(dialog,&draft)) return 0;
    draft.weapon=selection ? selection+9 : -1;
    draft.quad_without_upgrade=checked(GetDlgItem(dialog,IDC_LASER_QUAD));
    draft.use_secondary_firing_sound=checked(GetDlgItem(dialog,IDC_LASER_SOUND));
    /* Commit both sections together only after every cost has been validated. */
    mod_choices[salvo_ship]=draft;
    return 1;
}

static INT_PTR CALLBACK ship_dialog_proc(HWND dialog,UINT message,WPARAM w,LPARAM l) {
    static int initializing;
    int id=LOWORD(w);
    if (message==WM_INITDIALOG) {
        initializing=1;
        salvo_ship=(int)l;
        setup_ship_dialog(dialog);
        initializing=0;
        read_ship_costs(dialog,0);
        return TRUE;
    }
    if (message==WM_CTLCOLOREDIT) {
        int i;
        for (i=0;i<SALVO_ROWS;i++)
            if (salvo_row[i].invalid && (HWND)l==GetDlgItem(dialog,IDC_SALVO_FIRST+SALVO_CONTROLS*i+3))
                return (INT_PTR)invalid_cost_color((HDC)w);
        return FALSE;
    }
    if (message==WM_CLOSE) { EndDialog(dialog,IDCANCEL);return TRUE; }
    if (message!=WM_COMMAND || initializing) return FALSE;
    if (id==IDCANCEL) { EndDialog(dialog,IDCANCEL);return TRUE; }
    if (id==IDOK) {
        if (apply_ship_dialog(dialog)) EndDialog(dialog,IDOK);
        return TRUE;
    }
    if (id==IDC_LASER_PROJECTILE && HIWORD(w)==CBN_SELCHANGE) {
        refresh_laser_preview(dialog);
        return TRUE;
    }
    if (id>=IDC_SALVO_FIRST && id<IDC_SALVO_FIRST+SALVO_CONTROLS*SALVO_ROWS) {
        int row=(id-IDC_SALVO_FIRST)/SALVO_CONTROLS,control=(id-IDC_SALVO_FIRST)%SALVO_CONTROLS;
        if (control==0 && HIWORD(w)==BN_CLICKED)
            EnableWindow(GetDlgItem(dialog,id+3),checked(GetDlgItem(dialog,id)));
        else if (control==2 && HIWORD(w)==CBN_SELCHANGE)
            select_salvo_width(dialog,row);
        else if (control!=3 || HIWORD(w)!=EN_CHANGE) return FALSE;
        read_ship_costs(dialog,0);
        return TRUE;
    }
    return FALSE;
}

static void open_ship_dialog(int ship) {
    INT_PTR answer=DialogBoxParamA(instance,MAKEINTRESOURCEA(IDD_SALVOS),main_window,ship_dialog_proc,ship);
    if (answer==IDOK) {
        refresh_mod_summary(ship);
        refresh_mod_energy();
    }
    if (answer==-1) error_box(T(MOD_DIALOG_FAILED));
}

static void refresh_mod_paths(int refresh,int offer_sound_upgrade) {
    char game_data[D3_PATH],destination[D3_PATH],source[D3_PATH];
    const char *error=0;
    D3ModChoice choices[D3_MOD_SHIPS];
    int has_game=d3_mod_game_data_path(mod_game_folder,game_data);
    int has_target=has_game && d3_mod_destination(game_data,destination);
    int load_configuration=refresh==MOD_RELOAD_SETTINGS;
    int read_sounds=refresh!=MOD_REFRESH_PATHS;
    int loaded_settings=0,i;

    text(GetDlgItem(main_window,ID_GAME_FOLDER),has_game?mod_game_folder:"-");
    text(mod_base_name,has_game?mod_game_folder:T(MOD_BASE_HINT));
    text(mod_target,has_target?destination:T(MOD_NO_INSTALL_PATH));

    if(mod_extra_path[0])
        d3_string(source,sizeof(source),mod_extra_path);
    else
        d3_find_mod_template(game_data,source,&error);

    if(!error && read_sounds && (has_game || load_configuration))
        loaded_settings=d3_read_mod_file(game_data,source,choices,has_game?mod_info:0,&error);
    if(loaded_settings && load_configuration)
        load_mod_configuration(choices);
    if((read_sounds && !loaded_settings) || !has_game)
        d3_zero(mod_info,sizeof(mod_info));

    text(mod_extra_name,error?error:source);
    text(mod_energy_hint,mod_mixed_energy?T(MOD_MIXED_ENERGY):"");
    ShowWindow(mod_reset_extra,mod_extra_path[0] && IsWindowVisible(mod_extra_name)?SW_SHOWNA:SW_HIDE);
    for(int i=mod_settings_start;i<mod_settings_end;i++)
        EnableWindow(widgets[i].hwnd,has_game);
    if(loaded_settings && load_configuration && has_game)
        show_mod_firing_sound_options(choices,offer_sound_upgrade);
    for(i=0;i<D3_MOD_SHIPS;i++) {
        D3ModChoice *draft=&mod_choices[i];
        if(read_sounds || !has_game) {
            if (loaded_settings && has_game && !load_configuration) {
                int j;
                for (j=0; j<D3_SALVO_COUNT; j++)
                    if (!(draft->salvos & mod_info[i].available & (1<<j)))
                        draft->salvo_costs[j]=choices[i].salvo_costs[j];
            }
            mod_imported_salvos[i]=loaded_settings && has_game ? choices[i].salvos : 0;
            draft->salvos=load_configuration ? mod_imported_salvos[i] : draft->salvos & mod_info[i].available;
        }
        refresh_mod_summary(i);
    }
    EnableWindow(mod_install,has_target);
    EnableWindow(mod_manage,has_target);
    refresh_mod_energy();
    refresh_uninstall();
}

static void choose_mod_game_folder(void) {
    if(!d3_choose_game_folder(main_window,mod_game_folder)) return;
    refresh_mod_paths(mod_extra_path[0]?MOD_REFRESH_SOUNDS:MOD_RELOAD_SETTINGS,1);
    if(!mod_game_folder[0]) error_box(T(MOD_GAME_DATA_MISSING));
}

static void mod_file_changed(const char *selected,const char *active,int action) {
    (void)selected;(void)active;
    mod_extra_path[0]=0;
    refresh_mod_paths(MOD_RELOAD_SETTINGS,0);
    set_status(action==D3_ACTIVE ? T(MANAGER_SAVED):T(MANAGER_RESTORED));
}

static void manage_mods(int uninstall) {
    char data[D3_PATH],target[D3_PATH];
    if(!d3_mod_game_data_path(mod_game_folder,data) || !d3_mod_destination(data,target)) {
        error_box(T(MOD_GAME_DATA_MISSING));return;
    }
    d3_manage_dialog(main_window,instance,target,1,uninstall,0,mod_file_changed,0);
    refresh_mod_paths(MOD_REFRESH_PATHS,0);
}

static void save_file_changed(const char *selected,const char *active,int action) {
    int affected=game && (!lstrcmpiA(opened_path,selected) || !lstrcmpiA(opened_path,active));
    if(affected) {
        d3_free(opened.data);d3_zero(&opened,sizeof(opened));
        d3_free(game);game=0;opened_path[0]=0;inspecting_backup=0;
        show_save_header(0);text(review,T(REVIEW_HINT));
        enable_controls();select_page(HELP_PAGE);
    }
    if(action==D3_BACKUP && !game && !load_path(main_window,active,0)) return;
    set_status(action==D3_ACTIVE ? T(MANAGER_SAVED):T(MANAGER_RESTORED));
}

static void choose_mod_file(void) {
    char path[D3_PATH]="",game_data[D3_PATH];

    if(!d3_mod_game_data_path(mod_game_folder,game_data)) {
        refresh_mod_paths(MOD_REFRESH_PATHS,0);
        return;
    }

    if(!dialog_path(path,OPEN_DIALOG,T(MOD_OPEN_EXTRA),T(MOD_TEMPLATE_FILTER)))
        return;

    d3_string(mod_extra_path,sizeof(mod_extra_path),path);
    refresh_mod_paths(MOD_RELOAD_SETTINGS,1);
}

static void save_weapon_mod(int install) {
    D3ModChoice choices[D3_MOD_SHIPS];
    D3Buffer out;
    D3WriteReport report;
    char game_data[D3_PATH],path[D3_PATH]="extra.gam";
    const char *error;
    float energy;
    int i,keep_costs;

    if(!d3_mod_game_data_path(mod_game_folder,game_data)) {
        refresh_mod_paths(MOD_REFRESH_PATHS,0);
        error_box(T(MOD_GAME_DATA_MISSING));
        return;
    }

    if (!read_mod_energy(&energy,&keep_costs)) {
        SetFocus(mod_energy);
        SendMessageA(mod_energy,EM_SETSEL,0,-1);
        return;
    }
    for(i=0;i<D3_MOD_SHIPS;i++) {
        choices[i]=mod_choices[i];
        if(!keep_costs) choices[i].energy=0;
        choices[i].cost_mask=choices[i].salvos;
        choices[i].restore_salvos=mod_imported_salvos[i] & ~choices[i].salvos;
    }

    if(install) {
        char message[640];

        if(d3_install_weapon_mod(game_data,mod_extra_path,choices,energy,&report)) {
            d3_string(message,sizeof(message),T(MOD_INSTALLED));
            if(report.backup[0]) {
                d3_append(message,sizeof(message),T(MOD_BACKUP));
                d3_append(message,sizeof(message),report.backup);
            }
            refresh_mod_paths(mod_extra_path[0]?MOD_REFRESH_PATHS:MOD_RELOAD_SETTINGS,0);
            set_status(message);
        } else {
            d3_string(message,sizeof(message),report.error);
            if(report.recovery[0]) {
                d3_append(message,sizeof(message),T(MOD_BACKUP));
                d3_append(message,sizeof(message),report.recovery);
            }
            error_box(message);
        }
        return;
    }

    if(!d3_load_weapon_mod(game_data,mod_extra_path,choices,energy,&out,&error)) {
        error_box(error);
        return;
    }

    if(dialog_path(path,EXPORT_GAM_DIALOG,T(MOD_EXPORT),T(MOD_GAM_FILTER))) {
        if(d3_write_mod_file(path,&out,&error))
            set_status(T(MOD_SAVED));
        else
            error_box(error);
    }
    d3_free(out.data);
}

static void maximum_one(int i,int storage){char s[24];d3_format_u32(s,(!storage && use_caps())?caps[i]:65535);text(ammo[i],s);changed();}
static void select_all(int first,int on){int i;for(i=first;i<first+10;i++){check(owned[i],on);if(!on)text(ammo[i],"0");}refresh_weapons(1);changed();}
static void max_all(int first,int storage){int i;if(!storage && !use_caps()){error_box(T(LOAD_LIMITS_FIRST));return;}for(i=first;i<first+10;i++)if(checked(owned[i]) && uses_ammo(i))maximum_one(i,storage);}
static void label_tabs(UINT message) {
    TCITEMA item;
    int i;
    d3_zero(&item,sizeof(item));
    item.mask=TCIF_TEXT;
    for (i=0; i<PAGE_COUNT; i++) {
        item.pszText=(LPSTR)d3_text(page_names[i]);
        SendMessageA(tab,message,(WPARAM)i,(LPARAM)&item);
    }
}
static void refresh_weapon_choices(HWND combo,int first) {
    int i;
    LRESULT selection=SendMessageA(combo,CB_GETCURSEL,0,0);
    SendMessageA(combo,CB_RESETCONTENT,0,0);
    if (first)
        SendMessageA(combo,CB_ADDSTRING,0,(LPARAM)T(NO_SECONDARY));
    for (i=first; i<first+10; i++)
        SendMessageA(combo,CB_ADDSTRING,0,(LPARAM)d3_text(weapon_names[i]));
    SendMessageA(combo,CB_SETCURSEL,(WPARAM)selection,0);
}
static void refresh_countermeasure_choices(void) {
    int i,selected=(int)SendMessageA(countermeasure_active,CB_GETCURSEL,0,0);
    int choice=selected>=0 && selected<countermeasure_choice_count ? countermeasure_choices[selected] : -1;
    load_countermeasure_choices();
    for (i=0; i<countermeasure_choice_count; i++) {
        if (countermeasure_choices[i]!=choice) continue;
        SendMessageA(countermeasure_active,CB_SETCURSEL,(WPARAM)i,0);
        break;
    }
}
static void apply_language(D3Language language) {
    int i;
    char value[48];
    float cost;
    d3_set_language(language);
    loading=1;
    label_tabs(TCM_SETITEMA);
    refresh_disabled_tabs();
    for (i=0; i<widget_count; i++)
        if (widgets[i].caption!=D3_TEXT_NONE) text(widgets[i].hwnd,d3_text(widgets[i].caption));
    refresh_weapon_choices(primary,0);
    refresh_weapon_choices(secondary,10);
    get_text(mod_energy,value,sizeof(value));
    if (d3_parse_laser_energy(value,&cost)) {
        d3_localize_number(value);
        text(mod_energy,value);
    }
    refresh_mod_paths(MOD_REFRESH_PATHS,0);
    if (game) {
        refresh_player_inputs(1);
        refresh_countermeasure_choices();
        if (!game->inventory.count) {
            SendMessageA(saved_inventory,LB_RESETCONTENT,0,0);
            SendMessageA(saved_inventory,LB_ADDSTRING,0,(LPARAM)T(INVENTORY_EMPTY));
        }
        refresh_ship_labels();
        refresh_edit_notes();
        refresh_guidebot_text();
        refresh_map(0);
        refresh_effect_timers();
        refresh_weapons(0);
        refresh_review_text();
        set_status(dirty ? T(DIRTY) : inspecting_backup ? T(BACKUP_COPY_ONLY) : T(LOADED));
    } else {
        show_save_header(0);
        text(review,T(REVIEW_HINT));
        set_status(T(READY));
    }
    show_input_warning();
    loading=0;
}
static void open_language_menu(void) {
    HMENU menu=CreatePopupMenu();
    RECT anchor;
    int chosen=0;
    D3Language current=d3_language();
    if (!menu) return;
    if (GetWindowRect(language_button,&anchor) &&
        AppendMenuA(menu,MF_STRING | (current==D3_GERMAN ? MF_CHECKED : 0),D3_GERMAN,"&Deutsch (0,01)") &&
        AppendMenuA(menu,MF_STRING | (current==D3_GERMAN_CH ? MF_CHECKED : 0),D3_GERMAN_CH,"Deutsch (&Schweiz \xB7 0.01)") &&
        AppendMenuA(menu,MF_STRING | (current==D3_ENGLISH ? MF_CHECKED : 0),D3_ENGLISH,"&English (0.01)"))
        chosen=TrackPopupMenu(menu,TPM_LEFTALIGN|TPM_RETURNCMD,anchor.left,anchor.bottom,0,main_window,0);
    DestroyMenu(menu);
    if (chosen) apply_language((D3Language)chosen);
}
static int about_document_path(char path[MAX_PATH],const char *name) {
    DWORD size=GetModuleFileNameA(instance,path,MAX_PATH),attributes;
    if (!size || size>=MAX_PATH) return 0;
    while (size && path[size-1]!='\\' && path[size-1]!='/') size--;
    if (!size || d3_length(name)>=MAX_PATH-size) return 0;
    d3_string(path+size,MAX_PATH-size,name);
    attributes=GetFileAttributesA(path);
    return attributes!=INVALID_FILE_ATTRIBUTES && !(attributes&FILE_ATTRIBUTE_DIRECTORY);
}
static const char *about_notices_file(void) {
    char path[MAX_PATH];
    int english=d3_is_english();
    const char *preferred=english?"NOTICE.txt":"HINWEIS.txt";

    if (about_document_path(path,preferred))
        return preferred;
    return english?"HINWEIS.txt":"NOTICE.txt";
}
static void open_about_link(const char *target,const char *arguments) {
    if ((INT_PTR)ShellExecuteA(main_window,"open",target,arguments,0,SW_SHOWNORMAL)<=32)
        error_box(T(ABOUT_OPEN_FAILED));
}
static void open_about_document(const char *name) {
    char path[MAX_PATH],notepad[MAX_PATH],arguments[MAX_PATH+2];
    UINT size=GetWindowsDirectoryA(notepad,sizeof(notepad));
    if (!about_document_path(path,name) || !size || size>MAX_PATH-sizeof("\\notepad.exe")) {
        error_box(T(ABOUT_OPEN_FAILED));
        return;
    }
    /* Open the bundled text files without relying on file associations. */
    if (notepad[size-1]!='\\') d3_append(notepad,sizeof(notepad),"\\");
    d3_append(notepad,sizeof(notepad),"notepad.exe");
    arguments[0]='"';
    d3_string(arguments+1,sizeof(arguments)-1,path);
    d3_append(arguments,sizeof(arguments),"\"");
    open_about_link(notepad,arguments);
}
static void help_page(void) {
    char path[MAX_PATH];
    const struct {const char *file;D3Text caption;int command,width;} documents[]={
        {"LICENSE",D3_TEXT_ABOUT_LICENSE,ID_ABOUT_LICENSE,92},
        {about_notices_file(),D3_TEXT_ABOUT_NOTICES,ID_ABOUT_NOTICES,124},
        {historical_license_file,D3_TEXT_ABOUT_HISTORICAL_LICENSE,ID_ABOUT_HISTORICAL_LICENSE,137},
        {gcc_exception_file,D3_TEXT_ABOUT_GCC_EXCEPTION,ID_ABOUT_GCC_EXCEPTION,118}
    };
    int x=38;
    local_label(D3_TEXT_HELP_OPEN,38,163,681,48,HELP_PAGE);
    local_label(D3_TEXT_HELP_LEVEL_CHANGE_DETAILS,38,233,681,48,HELP_PAGE);
    local_label(D3_TEXT_HELP_LIMITS,38,303,323,56,HELP_PAGE);
    local_label(D3_TEXT_HELP_TIMERS,397,303,323,56,HELP_PAGE);
    local_label(D3_TEXT_HELP_PYRO_AND_BOT,38,379,681,42,HELP_PAGE);
    for (unsigned int i=0;i<sizeof(documents)/sizeof(documents[0]);i++) {
        if (!about_document_path(path,documents[i].file))
            continue;
        local_button(documents[i].caption,x,440,documents[i].width,documents[i].command,HELP_PAGE,0);
        x+=documents[i].width+8;
    }
    local_button(D3_TEXT_ABOUT_REPOSITORY,x,440,142,ID_ABOUT_REPOSITORY,HELP_PAGE,0);

    local_group(D3_TEXT_HELP_SAVES,24,146,710,68,HELP_PAGE);
    local_group(D3_TEXT_HELP_LEVEL_CHANGE,24,216,710,68,HELP_PAGE);
    local_group(D3_TEXT_HELP_LOADOUT,24,286,351,75,HELP_PAGE);
    local_group(D3_TEXT_HELP_EFFECTS,383,286,351,75,HELP_PAGE);
    local_group(D3_TEXT_HELP_SHIPS_AND_BOT,24,363,710,60,HELP_PAGE);
    local_group(D3_TEXT_ABOUT,24,425,710,42,HELP_PAGE);
}
static void player_page(void) {
    const int page=PLAYER_PAGE, value_x=138, value_width=96;
    const int label_width=96, normal_x=240, high_x=302;

    local_label(D3_TEXT_ENERGY,38,170,label_width,18,page);
    energy=edit(value_x,166,value_width,ID_ENERGY,page,0);
    button("Max 200",normal_x,165,56,ID_ENERGY_MAX,page,1);
    local_button(D3_TEXT_PLAYER_HIGH_VALUE,high_x,165,63,ID_ENERGY_HIGH,page,1);

    local_label(D3_TEXT_SHIELDS,38,198,label_width,18,page);
    shields=edit(value_x,194,value_width,ID_SHIELDS,page,0);
    button("Max 200",normal_x,193,56,ID_SHIELD_MAX,page,1);
    local_button(D3_TEXT_PLAYER_HIGH_VALUE,high_x,193,63,ID_SHIELD_HIGH,page,1);

    local_label(D3_TEXT_AFTERBURNER,38,226,label_width,18,page);
    afterburner=edit(value_x,222,value_width,ID_AB,page,0);
    local_button(D3_TEXT_FILL_AFTERBURNER,normal_x,221,56,ID_AB_MAX,page,1);
    local_button(D3_TEXT_PLAYER_HIGH_VALUE,high_x,221,63,ID_AB_HIGH,page,1);

    local_label(D3_TEXT_LIVES,38,254,label_width,18,page);
    lives=edit(value_x,250,value_width,ID_LIVES,page,1);
    local_label(D3_TEXT_SCORE,38,282,label_width,18,page);
    score=edit(value_x,278,value_width,ID_SCORE,page,0);

    cooler=local_checkbox(D3_TEXT_COOLER,38,351,300,ID_COOLER,page);
    converter=local_checkbox(D3_TEXT_CONVERTER,38,372,300,ID_CONVERTER,page);
    quad=local_checkbox(D3_TEXT_QUAD_LASERS,38,393,300,ID_QUAD,page);
    equipment_note=label("",38,416,321,33,page);

    god=local_checkbox(D3_TEXT_INVULNERABILITY,392,167,213,ID_GOD,page);
    god_renew=local_button(D3_TEXT_EXTEND_EFFECT,610,165,109,ID_GOD_RENEW,page,1);
    god_time=label("",392,191,327,18,page);
    cloak=local_checkbox(D3_TEXT_CLOAK,392,226,213,ID_CLOAK,page);
    cloak_renew=local_button(D3_TEXT_EXTEND_EFFECT,610,224,109,ID_CLOAK_RENEW,page,1);
    cloak_time=label("",392,250,327,18,page);
    rapid_fire=local_checkbox(D3_TEXT_RAPID_FIRE,392,274,327,ID_RAPID_FIRE,page);

    full_map=local_checkbox(D3_TEXT_REVEAL_MAP,392,331,325,ID_MAP,page);
    map_info=label("",392,365,326,55,page);

    local_group(D3_TEXT_SUPPLIES,24,146,347,181,page);
    local_group(D3_TEXT_EQUIPMENT,24,335,347,119,page);
    local_group(D3_TEXT_EFFECTS,378,146,356,151,page);
    local_group(D3_TEXT_MAP,378,308,356,146,page);
}
static void weapon_page(int first,int page){
    int i,y,heading_y=first?181:192,actions_y=first?437:443;
    HWND combo;
    local_label(D3_TEXT_ACTIVE_WEAPON,28,151,100,18,page);
    combo=control("COMBOBOX","",CBS_DROPDOWNLIST|WS_VSCROLL|WS_TABSTOP,131,147,230,245,first?ID_SECONDARY:ID_PRIMARY,page,1);
    if(first)secondary=combo;else primary=combo;
    refresh_weapon_choices(combo,first);
    if (!first) {
        primary_mod_hint=local_label(D3_TEXT_PRIMARY_MOD_HINT,131,172,440,18,page);
        local_button(D3_TEXT_MOD_TAB,580,167,120,ID_OPEN_MOD_TAB,page,0);
    }
    local_label(D3_TEXT_OWNED,28,heading_y,75,18,page);
    local_label(D3_TEXT_WEAPON,110,heading_y,180,18,page);
    local_label(D3_TEXT_AMMO,298,heading_y,115,18,page);
    label("Max",423,heading_y,65,18,page);
    local_label(D3_TEXT_SHIP_LIMIT,512,heading_y,185,18,page);
    for(i=first;i<first+10;i++){
        y=heading_y+20+(i-first)*23;
        owned[i]=checkbox("",51,y,35,ID_OWN+i,page);local_label(weapon_names[i],110,y+2,180,18,page);
        ammo[i]=edit(298,y-1,106,ID_AMMO+i,page,1);SendMessageA(ammo[i],EM_LIMITTEXT,5,0);
        max_buttons[i]=control("BUTTON","Max",BS_PUSHBUTTON|WS_TABSTOP,420,y-1,70,22,ID_MAX+i,page,1);cap_labels[i]=local_label(D3_TEXT_LIMIT_NOT_LOADED,512,y+2,185,18,page);
    }
    local_button(D3_TEXT_SELECT_ALL,28,actions_y,130,first?ID_ALL_SEC:ID_ALL_PRI,page,1);
    local_button(D3_TEXT_CLEAR_ALL,166,actions_y,130,first?ID_NONE_SEC:ID_NONE_PRI,page,1);
    local_button(D3_TEXT_FILL_SHIP_LIMIT,304,actions_y,204,first?ID_CAP_SEC:ID_CAP_PRI,page,1);
    local_button(D3_TEXT_FILL_STORAGE,516,actions_y,204,first?ID_STORE_SEC:ID_STORE_PRI,page,1);
}
static void countermeasure_page(void) {
    int page=COUNTERMEASURE_PAGE,i,y;
    char value[24];
    local_label(D3_TEXT_ACTIVE_COUNTERMEASURE,28,151,153,18,page);
    countermeasure_active=control("COMBOBOX","",CBS_DROPDOWNLIST|WS_VSCROLL|WS_TABSTOP,
        180,147,230,235,ID_COUNTERMEASURE_ACTIVE,page,1);
    local_label(D3_TEXT_OWNED,28,181,75,18,page);local_label(D3_TEXT_COUNTERMEASURE,110,181,180,18,page);
    local_label(D3_TEXT_COUNT,298,181,115,18,page);label("Max",423,181,65,18,page);local_label(D3_TEXT_GAME_LIMIT,512,181,185,18,page);
    for (i=0; i<D3_COUNTERMEASURE_TYPES; i++) {
        y=201+i*23;
        countermeasure_owned[i]=checkbox("",51,y,35,ID_COUNTERMEASURE_OWN+i,page);
        local_label(countermeasure_names[i],110,y+2,180,18,page);
        countermeasure_counts[i]=edit(298,y-1,106,ID_COUNTERMEASURE_COUNT+i,page,1);
        SendMessageA(countermeasure_counts[i],EM_LIMITTEXT,7,0);
        countermeasure_max[i]=control("BUTTON","Max",BS_PUSHBUTTON|WS_TABSTOP,420,y-1,70,22,ID_COUNTERMEASURE_MAX+i,page,1);
        d3_format_u32(value,(D3U32)d3_countermeasure_types[i].maximum);
        countermeasure_limit[i]=label(value,512,y+2,205,18,page);
    }
    local_button(D3_TEXT_SELECT_ALL,28,326,130,ID_ALL_COUNTERMEASURES,page,1);
    local_button(D3_TEXT_CLEAR_ALL,166,326,130,ID_NONE_COUNTERMEASURES,page,1);
    local_button(D3_TEXT_FILL_GAME_LIMIT,304,326,204,ID_CAP_COUNTERMEASURES,page,1);
    local_label(D3_TEXT_COUNTERMEASURE_HINT,28,359,701,18,page);
    extra_countermeasures=control("LISTBOX","",LBS_NOINTEGRALHEIGHT|WS_BORDER|WS_VSCROLL|WS_HSCROLL|WS_TABSTOP,
        28,383,701,73,0,page,1);
    SendMessageA(extra_countermeasures,LB_SETHORIZONTALEXTENT,2800,0);
}
static void inventory_page(int page) {
    int i,y;
    for (i=0; i<D3_CARGO_TYPES; i++) {
        y=166+i*46;
        label(d3_cargo_items[i].name,38,y+2,172,18,page);
        cargo_counts[i]=edit(217,y,130,ID_CARGO_COUNT+i,page,1);
        SendMessageA(cargo_counts[i],EM_LIMITTEXT,7,0);
        cargo_note[i]=control("STATIC","",SS_LEFT,38,y+23,309,21,ID_CARGO_NOTE+i,page,0);
    }
    local_label(D3_TEXT_CARGO_HINT,38,266,309,55,page);
    for (i=0; i<D3_STANDARD_SHIPS; i++)
        unlock_ships[i]=checkbox(d3_standard_ships[i],392,166+i*17,325,ID_SHIP_UNLOCK+i,page);
    unlock_black_pyro=checkbox(D3_BLACK_PYRO,392,217,325,ID_BLACK_PYRO_UNLOCK,page);
    prefer_black_pyro_button=local_button(D3_TEXT_BLACK_PYRO_ONLY,392,240,198,ID_BLACK_PYRO_PREFER,page,1);
    local_label(D3_TEXT_BLACK_PYRO_HINT,392,270,325,64,page);
    local_label(D3_TEXT_SAVED_ENTRIES,28,344,697,18,page);
    saved_inventory=control("LISTBOX","",LBS_NOINTEGRALHEIGHT|WS_BORDER|WS_VSCROLL|WS_HSCROLL|WS_TABSTOP,28,362,701,94,0,page,1);
    SendMessageA(saved_inventory,LB_SETHORIZONTALEXTENT,2800,0);
    local_group(D3_TEXT_ITEMS,24,146,338,181,page);
    local_group(D3_TEXT_SHIP_PERMISSIONS,378,146,356,190,page);
}
static void guidebot_page(void) {
    const D3Text supplies[]={D3_TEXT_BOT_EXTINGUISHER,D3_TEXT_BOT_WINGNUT,D3_TEXT_BOT_CONTROL,
        D3_TEXT_BOT_GUARDIAN,D3_TEXT_BOT_ANTIVIRUS};
    int i,y,page=GUIDEBOT_PAGE;
    guidebot_info=control("STATIC","",SS_LEFT,28,150,701,33,ID_GUIDEBOT_NOTE,page,0);
    label("Name",38,214,124,18,page);
    guidebot_name=edit(171,210,172,ID_GUIDEBOT_NAME,page,0);
    SendMessageA(guidebot_name,EM_LIMITTEXT,7,0);
    guidebot_chatter=local_checkbox(D3_TEXT_BOT_CHATTER,38,243,303,ID_GUIDEBOT_CHATTER,page);
    guidebot_shield=label("",38,271,303,34,page);
    for (i=0; i<D3_GUIDEBOT_POWERUPS; i++) {
        y=210+i*25;
        local_label(supplies[i],392,y+4,198,18,page);
        guidebot_supplies[i]=edit(606,y,62,ID_GUIDEBOT_SUPPLY+i,page,1);
        SendMessageA(guidebot_supplies[i],EM_LIMITTEXT,3,0);
        guidebot_max[i]=button("Max",674,y-1,43,ID_GUIDEBOT_MAX+i,page,1);
    }
    guidebot_select_all=local_button(D3_TEXT_SELECT_ALL,392,343,104,ID_GUIDEBOT_SELECT_ALL,page,1);
    guidebot_clear=local_button(D3_TEXT_CLEAR_ALL,502,343,104,ID_GUIDEBOT_CLEAR,page,1);
    guidebot_fill_owned=local_button(D3_TEXT_BOT_FILL_OWNED,612,343,105,ID_GUIDEBOT_FILL_OWNED,page,1);
    local_group(D3_TEXT_PROPERTIES,24,186,338,161,page);
    local_group(D3_TEXT_BOT_SUPPLIES,378,186,356,193,page);
}
static void weapon_mod_page(void) {
    int i,y;

    local_label(D3_TEXT_MOD_PURPOSE,28,143,695,18,MOD_PAGE);
    local_button(D3_TEXT_MOD_OPEN_BASE,28,165,165,ID_MOD_BASE,MOD_PAGE,0);
    mod_base_name=control("STATIC","",SS_PATHELLIPSIS|SS_NOPREFIX,202,169,521,18,0,MOD_PAGE,0);
    local_label(D3_TEXT_MOD_TARGET,28,194,165,16,MOD_PAGE);
    mod_target=control("STATIC","",SS_PATHELLIPSIS|SS_NOPREFIX,202,194,521,16,0,MOD_PAGE,0);

    mod_settings_start=widget_count;
    local_label(D3_TEXT_MOD_EDIT_HINT,28,220,695,20,MOD_PAGE);
    local_label(D3_TEXT_MOD_EXTRA_HINT,28,243,695,16,MOD_PAGE);
    local_button(D3_TEXT_MOD_OPEN_EXTRA,28,260,165,ID_MOD_EXTRA,MOD_PAGE,0);
    mod_extra_name=control("STATIC","",SS_PATHELLIPSIS,202,264,309,18,0,MOD_PAGE,0);
    mod_reset_extra=local_button(D3_TEXT_MOD_RESET_EXTRA,520,260,203,ID_MOD_RESET_EXTRA,MOD_PAGE,0);

    for(i=0;i<D3_MOD_SHIPS;i++) {
        y=288+i*23;
        label(d3_mod_ship_name(i),28,y+4,100,17,MOD_PAGE);
        mod_summary[i]=control("STATIC","",SS_ENDELLIPSIS|SS_NOPREFIX,132,y+4,443,17,ID_MOD_SUMMARY+i,MOD_PAGE,0);
        remember_caption(control("BUTTON",T(MOD_EDIT_SHIP),BS_PUSHBUTTON|WS_TABSTOP,
            583,y,140,22,ID_MOD_EDIT_SHIP+i,MOD_PAGE,0),D3_TEXT_MOD_EDIT_SHIP);
    }

    local_label(D3_TEXT_MOD_ENERGY,28,386,167,18,MOD_PAGE);
    mod_energy=control("EDIT","20",ES_AUTOHSCROLL|WS_TABSTOP,202,382,80,22,ID_MOD_ENERGY,MOD_PAGE,0);
    SendMessageA(mod_energy,EM_LIMITTEXT,40,0);
    mod_energy_hint=label("",290,385,433,27,MOD_PAGE);

    mod_install=local_button(D3_TEXT_MOD_INSTALL,28,415,172,ID_MOD_INSTALL,MOD_PAGE,0);
    mod_uninstall=local_button(D3_TEXT_MOD_UNINSTALL,206,415,190,ID_MOD_UNINSTALL,MOD_PAGE,0);
    local_button(D3_TEXT_MOD_EXPORT,421,415,142,ID_MOD_EXPORT,MOD_PAGE,0);
    mod_manage=local_button(D3_TEXT_MANAGE_MODS,569,415,154,ID_MANAGE_MODS,MOD_PAGE,0);
    local_label(D3_TEXT_MOD_INSTRUCTIONS,28,441,382,26,MOD_PAGE);
    local_label(D3_TEXT_MOD_EXPORT_HINT,421,441,302,26,MOD_PAGE);
    mod_settings_end=widget_count;
    refresh_mod_paths(MOD_RELOAD_SETTINGS,0);
}

static void make_build_footer(int right,int y) {
    const int version_width=64;

    if (D3_COMMIT_TEXT[0]) {
        char short_commit[9],caption[sizeof("(12345678)")];
        LOGFONTA link_font;
        HDC dc;
        int link_width=84;

        d3_string(short_commit,sizeof(short_commit),D3_COMMIT_TEXT);
        d3_string(caption,sizeof(caption),"(");
        d3_append(caption,sizeof(caption),short_commit);
        d3_append(caption,sizeof(caption),")");

        if (GetObjectA(font,sizeof(link_font),&link_font)) {
            link_font.lfUnderline=TRUE;
            commit_font=CreateFontIndirectA(&link_font);
        }
        dc=GetDC(main_window);
        if (dc) {
            RECT measured={0,0,0,0};
            HGDIOBJ previous_font=SelectObject(dc,commit_font?commit_font:font);
            if (DrawTextA(dc,caption,-1,&measured,DT_CALCRECT|DT_SINGLELINE|DT_NOPREFIX))
                link_width=measured.right+6;
            SelectObject(dc,previous_font);
            ReleaseDC(main_window,dc);
        }
        control("BUTTON",caption,BS_OWNERDRAW|WS_TABSTOP,right-link_width,y,link_width,VERSION_HEIGHT,ID_BUILD_COMMIT,-1,0);
        right-=link_width+2;
    }

    version_label=control("STATIC","v" D3_VERSION_TEXT,SS_RIGHT|SS_CENTERIMAGE|SS_NOPREFIX,
        right-version_width,y,version_width,VERSION_HEIGHT,0,-1,0);
}
static void draw_commit_link(const DRAWITEMSTRUCT *item) {
    char caption[sizeof("(12345678)")];
    RECT bounds=item->rcItem;
    HDC dc=item->hDC;
    HGDIOBJ previous_font=SelectObject(dc,commit_font?commit_font:font);
    COLORREF previous_color=SetTextColor(dc,GetSysColor(COLOR_HIGHLIGHT));
    int previous_mode=SetBkMode(dc,TRANSPARENT);

    get_text(item->hwndItem,caption,sizeof(caption));
    FillRect(dc,&bounds,GetSysColorBrush(COLOR_BTNFACE));
    DrawTextA(dc,caption,-1,&bounds,DT_CENTER|DT_VCENTER|DT_SINGLELINE|DT_NOPREFIX);
    if (item->itemState&ODS_FOCUS) DrawFocusRect(dc,&bounds);

    SetBkMode(dc,previous_mode);
    SetTextColor(dc,previous_color);
    SelectObject(dc,previous_font);
}
static void make_ui(void){
    HWND heading;
    font=(HFONT)GetStockObject(DEFAULT_GUI_FONT);title_font=CreateFontA(-18,0,0,0,FW_BOLD,0,0,0,DEFAULT_CHARSET,OUT_DEFAULT_PRECIS,CLIP_DEFAULT_PRECIS,DEFAULT_QUALITY,DEFAULT_PITCH|FF_SWISS,"MS Sans Serif");
    heading=label("DESCENT 3  -  SAVEGAME EDITOR / WINDOWS 98",12,1,503,22,-1);
    SendMessageA(heading,WM_SETFONT,(WPARAM)title_font,TRUE);
    local_label(D3_TEXT_SAVE_GAMES,12,24,440,16,-1);
    local_button(D3_TEXT_OPEN,12,41,76,ID_OPEN,-1,0);
    local_button(D3_TEXT_SAVE,94,41,124,ID_SAVE,-1,1);
    local_button(D3_TEXT_MANAGE_SAVES,224,41,98,ID_MANAGE_SAVES,-1,0);
    local_button(D3_TEXT_COPY,328,41,124,ID_COPY,-1,1);
    control("STATIC","",SS_ETCHEDVERT,463,24,2,41,0,-1,0);
    local_label(D3_TEXT_TOOLS,476,24,136,16,-1);
    local_button(D3_TEXT_RESET,476,41,108,ID_RESET,-1,1);
    local_button(D3_TEXT_LOAD_LIMITS,590,41,158,ID_LIMITS,-1,1);
    language_button=local_button(D3_TEXT_LANGUAGE,636,8,112,ID_LANGUAGE,-1,0);

    control("STATIC","",SS_ENDELLIPSIS|SS_NOPREFIX,12,73,322,17,ID_SAVE_NAME,-1,0);
    control("STATIC","",SS_ENDELLIPSIS|SS_NOPREFIX,12,91,322,17,ID_SAVE_DETAILS,-1,0);
    local_label(D3_TEXT_SAVE_FOLDER,346,73,132,17,-1);
    local_label(D3_TEXT_GAME_FOLDER,346,91,132,17,-1);
    control("STATIC","",SS_PATHELLIPSIS|SS_NOPREFIX,480,73,268,17,ID_SAVE_FOLDER,-1,0);
    control("STATIC","",SS_PATHELLIPSIS|SS_NOPREFIX,480,91,268,17,ID_GAME_FOLDER,-1,0);
    show_save_header(0);
    make_header_tips();
    player_page();weapon_page(0,PRIMARY_PAGE);weapon_page(10,SECONDARY_PAGE);countermeasure_page();inventory_page(INVENTORY_PAGE);guidebot_page();help_page();
    weapon_mod_page();
    local_button(D3_TEXT_CHECK_CHANGES,28,147,178,ID_CHECK,REVIEW_PAGE,1);
    review=control("EDIT",T(REVIEW_HINT),ES_MULTILINE|ES_READONLY|ES_AUTOVSCROLL|WS_VSCROLL|WS_HSCROLL,28,180,701,276,0,REVIEW_PAGE,0);
    hint=label("",12,475,736,16,-1);
    status=local_label(D3_TEXT_READY,12,STATUS_TOP,736,STATUS_HEIGHT,-1);
    input_warning=control("STATIC","",SS_LEFT,12,STATUS_TOP,736,STATUS_HEIGHT,ID_INPUT_WARNING,-1,0);
    make_build_footer(748,STATUS_TOP+STATUS_HEIGHT);

    for (int page=0; page<REVIEW_PAGE; page++)
        disabled_tab_captions[page]=control("STATIC","",SS_CENTER|SS_CENTERIMAGE|WS_DISABLED,0,0,0,0,0,-1,0);

    /* The tab background sits behind every page control. */
    tab=control(WC_TABCONTROLA,"",WS_TABSTOP,12,114,736,355,ID_TAB,-1,0);
    label_tabs(TCM_INSERTITEMA);
    enable_controls();
    select_page(HELP_PAGE);
}
static LRESULT CALLBACK window_proc(HWND hwnd,UINT message,WPARAM w,LPARAM l){
    int id,code,i,selected;D3Buffer out;NMHDR *notify;
    switch(message){
    case WM_CREATE:
        main_window=hwnd;
        invalid_cost_brush=CreateSolidBrush(INVALID_COST_COLOR);
        make_ui();
        return 0;
    case WM_CTLCOLOREDIT:
        if ((HWND)l==mod_energy && mod_energy_invalid) return (LRESULT)invalid_cost_color((HDC)w);
        for (int i=0;i<3;i++) if (invalid_player[i]==(HWND)l) return (LRESULT)invalid_cost_color((HDC)w);
        break;
    case WM_ACTIVATE:
        if(LOWORD(w)!=WA_INACTIVE && active_page==MOD_PAGE && mod_uninstall) refresh_uninstall();
        break;
    case WM_CTLCOLORSTATIC:
        if (is_edit_note((HWND)l)) {
            COLORREF bg=GetSysColor(COLOR_BTNFACE);
            int light=GetRValue(bg)+GetGValue(bg)+GetBValue(bg)>600;
            SetTextColor((HDC)w,light ? RGB(132,74,2) : GetSysColor(COLOR_BTNTEXT));
            SetBkMode((HDC)w,TRANSPARENT);
            return (LRESULT)GetSysColorBrush(COLOR_BTNFACE);
        }
        if ((HWND)l==primary_mod_hint || (HWND)l==version_label) {
            SetTextColor((HDC)w,GetSysColor(COLOR_GRAYTEXT));
            SetBkMode((HDC)w,TRANSPARENT);
            return (LRESULT)GetSysColorBrush(COLOR_BTNFACE);
        }
        break;
    case WM_DRAWITEM:
        if (w==ID_BUILD_COMMIT) {
            draw_commit_link((const DRAWITEMSTRUCT*)l);
            return TRUE;
        }
        break;
    case WM_NOTIFY:
        notify=(NMHDR*)l;
        if(notify->hwndFrom==header_tips && notify->code==TTN_GETDISPINFOA) {
            ((NMTTDISPINFOA*)l)->lpszText=(LPSTR)header_tip(notify->idFrom);
            return 0;
        }
        if (notify->hwndFrom==tab && notify->code==TCN_SELCHANGE) {
            selected=(int)SendMessageA(tab,TCM_GETCURSEL,0,0);
            if (page_available(selected))
                show_page(selected);
            else
                SendMessageA(tab,TCM_SETCURSEL,(WPARAM)active_page,0);
        }
        return 0;
    case WM_COMMAND:
        id=LOWORD(w);code=HIWORD(w);if(loading)return 0;
        if(id==ID_OPEN){choose_open();return 0;}if(id==ID_LANGUAGE){open_language_menu();return 0;}
        if(code==BN_CLICKED && id==ID_ABOUT_LICENSE){open_about_document("LICENSE");return 0;}
        if(code==BN_CLICKED && id==ID_ABOUT_NOTICES){open_about_document(about_notices_file());return 0;}
        if(code==BN_CLICKED && id==ID_ABOUT_HISTORICAL_LICENSE){open_about_document(historical_license_file);return 0;}
        if(code==BN_CLICKED && id==ID_ABOUT_GCC_EXCEPTION){open_about_document(gcc_exception_file);return 0;}
        if(code==BN_CLICKED && id==ID_ABOUT_REPOSITORY){open_about_link(REPOSITORY_URL,0);return 0;}
        if(code==BN_CLICKED && id==ID_BUILD_COMMIT){open_about_link(REPOSITORY_URL "/commit/" D3_COMMIT_TEXT,0);return 0;}
        if(code==BN_CLICKED && id==ID_OPEN_MOD_TAB) {
            select_page(MOD_PAGE);
            return 0;
        }
        if(code==BN_CLICKED && id==ID_MANAGE_SAVES) {
            const char *folder=d3_manage_dialog(main_window,instance,game?opened_path:0,0,0,
                                                dirty?opened_path:0,save_file_changed,load_path);
            if(folder) show_save_header(folder);
            return 0;
        }
        if(code==BN_CLICKED && id==ID_MANAGE_MODS){manage_mods(0);return 0;}
        if(code==BN_CLICKED && id==ID_MOD_UNINSTALL){manage_mods(1);return 0;}
        if(code==BN_CLICKED && id==ID_MOD_BASE){choose_mod_game_folder();return 0;}
        if(code==BN_CLICKED && id==ID_MOD_EXTRA){choose_mod_file();return 0;}
        if(code==BN_CLICKED && id==ID_MOD_RESET_EXTRA){mod_extra_path[0]=0;refresh_mod_paths(MOD_RELOAD_SETTINGS,0);return 0;}
        if(code==BN_CLICKED && id==ID_MOD_INSTALL){save_weapon_mod(1);return 0;}
        if(code==BN_CLICKED && id==ID_MOD_EXPORT){save_weapon_mod(0);return 0;}
        if(code==EN_CHANGE && id==ID_MOD_ENERGY){refresh_mod_energy();return 0;}
        if(code==BN_CLICKED && id>=ID_MOD_EDIT_SHIP && id<ID_MOD_EDIT_SHIP+D3_MOD_SHIPS) {
            open_ship_dialog(id-ID_MOD_EDIT_SHIP);
            return 0;
        }
        if(!game)return 0;
        if(code==EN_CHANGE){
            if(!loading && id>=ID_ENERGY && id<=ID_AB) refresh_player_inputs(0);
            if(id>=ID_COUNTERMEASURE_COUNT && id<ID_COUNTERMEASURE_COUNT+D3_COUNTERMEASURE_TYPES){refresh_countermeasures(1);changed();}
            if((id>=ID_ENERGY && id<=ID_SCORE) || (id>=ID_AMMO && id<ID_AMMO+20) ||
                (id>=ID_CARGO_COUNT && id<ID_CARGO_COUNT+D3_CARGO_TYPES) || id==ID_GUIDEBOT_NAME ||
                (id>=ID_GUIDEBOT_SUPPLY && id<ID_GUIDEBOT_SUPPLY+D3_GUIDEBOT_POWERUPS))changed();
            return 0;
        }
        if(id==ID_COUNTERMEASURE_ACTIVE && code==CBN_SELCHANGE){select_countermeasure();return 0;}
        if(id==ID_PRIMARY && code==CBN_SELCHANGE){
            selected=(int)SendMessageA(primary,CB_GETCURSEL,0,0);
            if(selected>=0 && selected<10) {
                saved_secondary_primary=-1;
                check(owned[selected],1);
            }
            refresh_weapons(1);changed();return 0;
        }
        if(id==ID_SECONDARY && code==CBN_SELCHANGE){selected=(int)SendMessageA(secondary,CB_GETCURSEL,0,0);if(selected==0)select_all(10,0);else if(selected>0){check(owned[selected+9],1);refresh_weapons(1);changed();}return 0;}
        if(code!=BN_CLICKED)return 0;
        if(id>=ID_COUNTERMEASURE_OWN && id<ID_COUNTERMEASURE_OWN+D3_COUNTERMEASURE_TYPES){i=id-ID_COUNTERMEASURE_OWN;set_countermeasure_count(i,checked(countermeasure_owned[i]));return 0;}
        if(id>=ID_COUNTERMEASURE_MAX && id<ID_COUNTERMEASURE_MAX+D3_COUNTERMEASURE_TYPES){i=id-ID_COUNTERMEASURE_MAX;set_countermeasure_count(i,d3_countermeasure_types[i].maximum);return 0;}
        if (id>=ID_GUIDEBOT_MAX && id<ID_GUIDEBOT_MAX+D3_GUIDEBOT_POWERUPS) {
            if (game->guidebot.offset) {
                char value[24];
                d3_format_u32(value,D3_GUIDEBOT_MAX_COUNT);
                text(guidebot_supplies[id-ID_GUIDEBOT_MAX],value);
                changed();
            }
            return 0;
        }
        if(id>=ID_SHIP_UNLOCK && id<ID_SHIP_UNLOCK+D3_STANDARD_SHIPS){refresh_ship_controls();changed();return 0;}
        if(id==ID_BLACK_PYRO_PREFER){select_black_pyro();return 0;}
        if(id==ID_BLACK_PYRO_UNLOCK){changed();return 0;}
        if(id>=ID_OWN && id<ID_OWN+20){i=id-ID_OWN;if(!checked(owned[i]))text(ammo[i],"0");refresh_weapons(1);changed();return 0;}
        if(id>=ID_MAX && id<ID_MAX+20){maximum_one(id-ID_MAX,0);return 0;}
        switch(id){
        case ID_SAVE:save_game(0);break;case ID_COPY:save_game(1);break;case ID_RESET:load_values();set_status(T(VALUES_RESET));break;case ID_LIMITS:choose_limits();break;
        case ID_CHECK:if(build_output(&out,0))d3_free(out.data);break;
        case ID_ENERGY_MAX:text(energy,"200");changed();break;case ID_SHIELD_MAX:text(shields,"200");changed();break;case ID_AB_MAX:text(afterburner,"5");changed();break;
        case ID_ENERGY_HIGH:text(energy,high_player_value);changed();break;
        case ID_SHIELD_HIGH:text(shields,high_player_value);changed();break;
        case ID_AB_HIGH:text(afterburner,high_player_value);changed();break;
        case ID_GOD:case ID_GOD_RENEW:god_request=checked(god);refresh_effect_timers();changed();break;
        case ID_CLOAK:case ID_CLOAK_RENEW:cloak_request=checked(cloak);refresh_effect_timers();changed();break;
        case ID_RAPID_FIRE:rapid_fire_request=checked(rapid_fire);changed();break;
        case ID_COOLER:cooler_request=checked(cooler);changed();break;case ID_CONVERTER:converter_request=checked(converter);changed();break;case ID_QUAD:quad_request=checked(quad);changed();break;case ID_MAP:changed();break;
        case ID_ALL_PRI:select_all(0,1);break;case ID_NONE_PRI:select_all(0,0);break;case ID_ALL_SEC:select_all(10,1);break;case ID_NONE_SEC:select_all(10,0);break;
        case ID_CAP_PRI:max_all(0,0);break;case ID_STORE_PRI:max_all(0,1);break;case ID_CAP_SEC:max_all(10,0);break;case ID_STORE_SEC:max_all(10,1);break;
        case ID_ALL_COUNTERMEASURES:change_all_countermeasures(1);break;
        case ID_NONE_COUNTERMEASURES:change_all_countermeasures(0);break;
        case ID_CAP_COUNTERMEASURES:change_all_countermeasures(2);break;
        case ID_GUIDEBOT_CHATTER:changed();break;
        case ID_GUIDEBOT_CLEAR:
        case ID_GUIDEBOT_SELECT_ALL:
        case ID_GUIDEBOT_FILL_OWNED:change_guidebot_supplies(id);break;
        }return 0;
    case WM_CLOSE:if(!dirty || d3_confirm_discard(hwnd))DestroyWindow(hwnd);return 0;
    case WM_DESTROY:
        if (invalid_cost_brush) DeleteObject(invalid_cost_brush);
        if (title_font) DeleteObject(title_font);
        if (commit_font) DeleteObject(commit_font);
        PostQuitMessage(0);
        return 0;
    }
    return DefWindowProcA(hwnd,message,w,l);
}
/* Deliberate custom entry point: no MinGW CRT startup or runtime imports. */
void WINAPI WinMainCRTStartup(void){
    WNDCLASSA wc;RECT rect,work;MSG message;DWORD style=WS_OVERLAPPED|WS_CAPTION|WS_SYSMENU|WS_MINIMIZEBOX|WS_CLIPCHILDREN;int x,y;const char *cmd;char argument[260];D3U32 n=0;
    instance=GetModuleHandleA(0);InitCommonControls();d3_zero(&wc,sizeof(wc));wc.style=CS_HREDRAW|CS_VREDRAW;wc.lpfnWndProc=window_proc;wc.hInstance=instance;
    wc.hIcon=LoadIconA(instance,MAKEINTRESOURCEA(IDI_D3EDIT98));
    wc.hCursor=LoadCursorA(0,IDC_ARROW);wc.hbrBackground=(HBRUSH)(COLOR_BTNFACE+1);wc.lpszClassName="D3SaveEditor98";
    if(!RegisterClassA(&wc))ExitProcess(1);rect.left=rect.top=0;rect.right=760;
    rect.bottom=STATUS_TOP+STATUS_HEIGHT+VERSION_HEIGHT+3;
    AdjustWindowRectEx(&rect,style,FALSE,WS_EX_CONTROLPARENT);
    work.left=work.top=0;work.right=GetSystemMetrics(SM_CXSCREEN);work.bottom=GetSystemMetrics(SM_CYSCREEN);
    SystemParametersInfoA(SPI_GETWORKAREA,0,&work,0);
    x=work.left+(work.right-work.left-(rect.right-rect.left))/2;y=work.top+(work.bottom-work.top-(rect.bottom-rect.top))/2;if(x<0)x=0;if(y<0)y=0;
    main_window=CreateWindowExA(WS_EX_CONTROLPARENT,wc.lpszClassName,"Descent 3 Savegame Editor - Windows 98",style,x,y,rect.right-rect.left,rect.bottom-rect.top,0,0,instance,0);
    if(!main_window)ExitProcess(1);ShowWindow(main_window,SW_SHOW);UpdateWindow(main_window);
    cmd=GetCommandLineA();if(*cmd=='"'){cmd++;while(*cmd && *cmd!='"')cmd++;if(*cmd)cmd++;}else while(*cmd && *cmd!=' ')cmd++;
    while(*cmd==' ')cmd++;if(*cmd=='"'){cmd++;while(*cmd && *cmd!='"' && n<259)argument[n++]=*cmd++;}else while(*cmd && *cmd!=' ' && n<259)argument[n++]=*cmd++;argument[n]=0;
    if(n)load_path(main_window,argument,0);
    while(GetMessageA(&message,0,0,0)>0){if(!IsDialogMessageA(main_window,&message)){TranslateMessage(&message);DispatchMessageA(&message);}}
    d3_free(opened.data);d3_free(game);ExitProcess(0);
}
