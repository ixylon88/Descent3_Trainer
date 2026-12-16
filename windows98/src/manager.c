/* SPDX-License-Identifier: GPL-3.0-or-later */
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <shlobj.h>
#include <objbase.h>
#include "manager.h"
#include "d3text.h"

typedef struct {
    char name[48];
    DWORD size,high;
    FILETIME time;
} FileRow;

/* There is one modal manager. All strings refer to this dialog's folder. */
static struct {
    char folder[D3_PATH];
    int mods;
    const char *dirty;
    D3FileChange changed;
} manager;

int d3_choose_folder(HWND owner,const char *title,char folder[D3_PATH]) {
    BROWSEINFOA browse;
    LPITEMIDLIST selected;
    LPMALLOC allocator;
    char display_name[MAX_PATH];
    int ok=0;
    if(FAILED(CoInitialize(0))) goto error;
    if(FAILED(SHGetMalloc(&allocator))) {CoUninitialize();goto error;}
    d3_zero(&browse,sizeof(browse));
    browse.hwndOwner=owner;
    browse.pszDisplayName=display_name;
    browse.lpszTitle=title;
    browse.ulFlags=BIF_RETURNONLYFSDIRS | BIF_EDITBOX;
    selected=SHBrowseForFolderA(&browse);
    if(selected) {
        ok=SHGetPathFromIDListA(selected,folder);
        allocator->lpVtbl->Free(allocator,selected);
    }
    allocator->lpVtbl->Release(allocator);
    CoUninitialize();
    if(selected && !ok) goto error;
    return ok;
error:
    MessageBoxA(owner,T(DIALOG_FAILED),T(ERROR_TITLE),MB_OK|MB_ICONERROR);
    return 0;
}

static void message(HWND owner,const char *error) {
    MessageBoxA(owner,error,T(ERROR_TITLE),MB_OK|MB_ICONERROR);
}

static int set_folder(HWND owner,const char *folder) {
    D3U32 n=d3_length(folder);
    if(!n || n+43>=D3_PATH) {message(owner,T(DESTINATION_PATH));return 0;}
    d3_string(manager.folder,D3_PATH,folder);
    if(folder[n-1]!='\\' && folder[n-1]!='/') d3_append(manager.folder,D3_PATH,"\\");
    return 1;
}

static void full_name(char *path,const char *name) {
    d3_string(path,D3_PATH,manager.folder);
    d3_append(path,D3_PATH,name);
}

static int usable(WIN32_FIND_DATAA *data) {
    return !(data->dwFileAttributes&(FILE_ATTRIBUTE_DIRECTORY|FILE_ATTRIBUTE_REPARSE_POINT)) &&
           d3_managed_name(data->cFileName,manager.mods);
}

static void record(FileRow *row,WIN32_FIND_DATAA *data) {
    d3_string(row->name,sizeof(row->name),data->cFileName);
    row->size=data->nFileSizeLow;
    row->high=data->nFileSizeHigh;
    row->time=data->ftLastWriteTime;
}

static int unchanged(const char *path,const FileRow *row) {
    WIN32_FIND_DATAA data;
    HANDLE search=FindFirstFileA(path,&data);
    if(search==INVALID_HANDLE_VALUE) return 0;
    FindClose(search);
    return usable(&data) && d3_string_iequal(row->name,data.cFileName) &&
        data.nFileSizeLow==row->size && data.nFileSizeHigh==row->high &&
        d3_equal(&data.ftLastWriteTime,&row->time,sizeof(FILETIME));
}

static const char *action_label(int action) {
    if(action==D3_BACKUP) return T(MANAGER_RESTORE);
    return manager.mods?T(MOD_UNINSTALL):T(MANAGER_DEACTIVATE);
}

static void change(HWND owner,FileRow *row,FileRow *current) {
    char source[D3_PATH],active[D3_PATH],name[10],prompt[1152];
    D3WriteReport report;
    int action=d3_managed_name(row->name,manager.mods);
    d3_string(name,manager.mods?10:9,row->name);
    full_name(active,name);
    full_name(source,row->name);
    if(manager.dirty && (!lstrcmpiA(source,manager.dirty) || !lstrcmpiA(active,manager.dirty))) {
        message(owner,T(MANAGER_DIRTY));return;
    }
    d3_string(prompt,sizeof(prompt),action==D3_BACKUP?T(MANAGER_RESTORE_CONFIRM):T(MANAGER_DISABLE_CONFIRM));
    if(manager.mods) {
        d3_append(prompt,sizeof(prompt),"\r\n");
        d3_append(prompt,sizeof(prompt),T(MANAGER_MOD_WARNING));
    }
    d3_append(prompt,sizeof(prompt),"\r\n\r\n");
    d3_append(prompt,sizeof(prompt),source);
    if(MessageBoxA(owner,prompt,action_label(action),MB_YESNO|MB_DEFBUTTON2|MB_ICONQUESTION)!=IDYES) return;
    if(!unchanged(source,row) || (current && !unchanged(active,current))) {message(owner,T(MANAGER_CHANGED));return;}
    if(!d3_manage_file(source,manager.mods,action,current!=0,&report)) {
        d3_string(prompt,sizeof(prompt),report.error);
        if(report.recovery[0]) {
            d3_append(prompt,sizeof(prompt),"\r\n");
            d3_append(prompt,sizeof(prompt),report.recovery);
        }
        message(owner,prompt);
        return;
    }
    manager.changed(source,active,action);
}

static FileRow *item(HWND list,int index) {
    LRESULT data=SendMessageA(list,LB_GETITEMDATA,index,0);
    return data==LB_ERR ? 0 : (FileRow*)data;
}

static void clear_files(HWND list) {
    int i,count=(int)SendMessageA(list,LB_GETCOUNT,0,0);
    for(i=0;i<count;i++) d3_free(item(list,i));
    SendMessageA(list,LB_RESETCONTENT,0,0);
}

static FileRow *selection(HWND dlg) {
    HWND list=GetDlgItem(dlg,IDC_FILES);
    int index=(int)SendMessageA(list,LB_GETCURSEL,0,0);
    FileRow *row=index==LB_ERR?0:item(list,index);
    int action=row?d3_managed_name(row->name,manager.mods):0;
    HWND button=GetDlgItem(dlg,IDC_FILE_ACTION);
    SetWindowTextA(button,action_label(action));
    EnableWindow(button,row!=0);
    return row;
}

static void refresh_files(HWND dlg) {
    HWND list=GetDlgItem(dlg,IDC_FILES);
    WIN32_FIND_DATAA data;
    char path[D3_PATH],caption[100];
    HANDLE search;
    DWORD result;
    clear_files(list);
    SetWindowTextA(GetDlgItem(dlg,IDC_LOCATION),manager.folder);
    full_name(path,manager.mods?"extra.gam*":"saveg*");
    search=FindFirstFileA(path,&data);
    if(search!=INVALID_HANDLE_VALUE) {
        do {
            int n;
            FileRow *row;
            if(!usable(&data)) continue;
            row=d3_alloc(sizeof(*row));
            if(!row) {message(dlg,T(OUT_OF_MEMORY));break;}
            record(row,&data);
            d3_string(caption,sizeof(caption),row->name);
            d3_append(caption,sizeof(caption), "    [");
            d3_append(caption,sizeof(caption), d3_managed_name(row->name,manager.mods)==D3_ACTIVE ? T(MANAGER_ACTIVE) : "Backup");
            d3_append(caption,sizeof(caption),"]");
            n=(int)SendMessageA(list,LB_ADDSTRING,0,(LPARAM)caption);
            if(n<0 || SendMessageA(list,LB_SETITEMDATA,n,(LPARAM)row)==LB_ERR) {
                if(n>=0) SendMessageA(list,LB_DELETESTRING,n,0);
                d3_free(row);message(dlg,T(OUT_OF_MEMORY));break;
            }
        } while(FindNextFileA(search,&data));
        result=GetLastError();
        FindClose(search);
        if(result!=ERROR_NO_MORE_FILES) message(dlg,T(MANAGER_CHANGED));
    } else if(GetLastError()!=ERROR_FILE_NOT_FOUND) message(dlg,T(MANAGER_CHANGED));
    SetWindowTextA(GetDlgItem(dlg,IDC_MANAGER_HINT),SendMessageA(list,LB_GETCOUNT,0,0)>0 ? T(MANAGER_HINT):T(MANAGER_EMPTY));
    selection(dlg);
}

static INT_PTR CALLBACK files_proc(HWND dlg,UINT msg,WPARAM w,LPARAM l) {
    HWND list=GetDlgItem(dlg,IDC_FILES);
    (void)l;
    if(msg==WM_INITDIALOG) {
        SetWindowTextA(dlg,manager.mods?T(MANAGER_MODS):T(MANAGER_SAVES));
        SetWindowTextA(GetDlgItem(dlg,IDC_CHOOSE_FOLDER),T(MANAGER_FOLDER));
        SetWindowTextA(GetDlgItem(dlg,IDC_REFRESH_FILES),T(MANAGER_REFRESH));
        SetWindowTextA(GetDlgItem(dlg,IDCANCEL),T(MANAGER_CLOSE));
        if(manager.mods) ShowWindow(GetDlgItem(dlg,IDC_CHOOSE_FOLDER),SW_HIDE);
        refresh_files(dlg);
        return TRUE;
    }
    if(msg==WM_CLOSE || (msg==WM_COMMAND && LOWORD(w)==IDCANCEL)) {
        clear_files(list);EndDialog(dlg,0);return TRUE;
    }
    if(msg!=WM_COMMAND) return FALSE;
    switch(LOWORD(w)) {
        case IDC_FILES: selection(dlg);return TRUE;
        case IDC_REFRESH_FILES: refresh_files(dlg);return TRUE;
        case IDC_CHOOSE_FOLDER: {
            char folder[D3_PATH];
            if(!manager.mods && d3_choose_folder(dlg,T(MANAGER_SAVES),folder) && set_folder(dlg,folder))
                refresh_files(dlg);
            return TRUE;
        }
        case IDC_FILE_ACTION: {
            FileRow *row=selection(dlg),*active=0;
            int i,count=(int)SendMessageA(list,LB_GETCOUNT,0,0);
            char name[10];
            if(!row) return TRUE;
            d3_string(name,manager.mods?10:9,row->name);
            for(i=0;i<count;i++) if(d3_string_iequal(item(list,i)->name,name)) active=item(list,i);
            change(dlg,row,active);
            refresh_files(dlg);
            return TRUE;
        }
    }
    return FALSE;
}

void d3_manage_dialog(HWND owner,HINSTANCE instance,const char *initial,int mods,int uninstall,
                      const char *dirty_path,D3FileChange changed) {
    char folder[D3_PATH];
    D3U32 n;
    manager.mods=mods;
    manager.dirty=dirty_path;
    manager.changed=changed;
    if(initial && *initial) {
        n=d3_length(initial);
        while(n && initial[n-1]!='/' && initial[n-1]!='\\') n--;
        if(!n) {message(owner,T(INVALID_PATH));return;}
        d3_string(folder,n+1,initial);
    } else if(mods || !d3_choose_folder(owner,T(MANAGER_SAVES),folder)) return;
    if(!set_folder(owner,folder)) return;
    if(uninstall) {
        WIN32_FIND_DATAA data;
        FileRow row;
        HANDLE search=FindFirstFileA(initial,&data);
        if(search==INVALID_HANDLE_VALUE) {message(owner,T(MANAGER_CHANGED));return;}
        FindClose(search);
        if(!usable(&data)) {message(owner,T(MANAGER_CHANGED));return;}
        record(&row,&data);
        change(owner,&row,&row);
    } else if(DialogBoxParamA(instance,MAKEINTRESOURCEA(IDD_FILES),owner,files_proc,0)==-1)
        message(owner,T(DIALOG_FAILED));
}
