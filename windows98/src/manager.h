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
int d3_choose_folder(HWND owner,const char *title,char folder[D3_PATH]);
typedef void (*D3FileChange)(const char *selected,const char *active,int action);
void d3_manage_dialog(HWND owner,HINSTANCE instance,const char *initial,int mods,int uninstall,
                      const char *dirty_path,D3FileChange changed);
#endif
#endif
