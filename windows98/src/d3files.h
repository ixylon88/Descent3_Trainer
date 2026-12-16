/* SPDX-License-Identifier: GPL-3.0-or-later */
#ifndef D3_FILES_H
#define D3_FILES_H
#include "d3core.h"
#define D3_PATH 260
typedef struct {char backup[D3_PATH],recovery[D3_PATH];const char *error;} D3WriteReport;
enum { D3_ACTIVE=1, D3_BACKUP=2 };
int d3_managed_name(const char *name,int mod);
int d3_can_uninstall_mod(const char *path);
void d3_parent_folder(const char *path,char dir[D3_PATH]);
int d3_manage_file(const char *path,int mod,int action,int had_active,D3WriteReport *report);
int d3_read_file(const char *path,D3Buffer *out,const char **error);
int d3_write_file(const char *source,const D3U8 expected_hash[32],const char *destination,const D3Game *original,const D3Options *requested,const D3Buffer *out,D3WriteReport *report);
int d3_load_limits_file(const char *path,const char *ship,D3U16 caps[21],const char **error);
int d3_mod_game_data_path(const char *folder,char path[D3_PATH]);
int d3_mod_destination(const char *game,char path[D3_PATH]);
int d3_find_mod_template(const char *game,char source[D3_PATH],const char **error);
int d3_read_mod_file(const char *game,const char *source,D3ModChoice choices[D3_MOD_SHIPS],
                     D3ModInfo sounds[D3_MOD_SHIPS],const char **error);
int d3_load_weapon_mod(const char *game_path,const char *extra_path,const D3ModChoice choices[D3_MOD_SHIPS],
                       float energy,D3Buffer *out,const char **error);
int d3_write_mod_file(const char *destination,const D3Buffer *out,const char **error);
int d3_install_weapon_mod(const char *game_path,const char *extra_path,const D3ModChoice choices[D3_MOD_SHIPS],
                          float energy,D3WriteReport *report);
#endif
