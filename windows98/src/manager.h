/* SPDX-License-Identifier: GPL-3.0-or-later */
#ifndef D3_MANAGER_H
#define D3_MANAGER_H
#define IDD_FILES 600
#define IDC_LOCATION 601
#define IDC_CHOOSE_FOLDER 602
#define IDC_FILES 603
#define IDC_FILE_ACTION 604
#define IDC_REFRESH_FILES 605
#define IDC_MANAGER_HINT 606
#ifndef RC_INVOKED
#include "d3files.h"
void d3_game_data_folder(char folder[D3_PATH]);
void d3_remember_game_data(const char *folder);
int d3_choose_game_folder(HWND owner,char current[D3_PATH]);
typedef void (*D3FileChange)(const char *selected,const char *active,int action);
/* The selected directory is valid until the next manager opens. */
const char *d3_manage_dialog(HWND owner,HINSTANCE instance,const char *initial,int mods,int uninstall,
                      const char *dirty_path,D3FileChange changed);
#endif
#endif
