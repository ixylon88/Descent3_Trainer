/* SPDX-License-Identifier: GPL-3.0-or-later
 * Windows implementation imports only ANSI Win32 APIs available on Win9x.
 * Replacement uses two checked MoveFileA calls plus rollback, not MoveFileEx,
 * ReplaceFile, Unicode APIs or a claim of transactional FAT writes.
 */
#include "d3files.h"
#include "d3text.h"
#ifdef _WIN32
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
typedef HANDLE F;
#define BAD_FILE INVALID_HANDLE_VALUE
static F open_read(const char *p){return CreateFileA(p,GENERIC_READ,FILE_SHARE_READ,0,OPEN_EXISTING,FILE_ATTRIBUTE_NORMAL,0);}
static void close_file(F f){if(f!=BAD_FILE)CloseHandle(f);}
static int file_size(F f,D3U32 *n){DWORD high=0,low=GetFileSize(f,&high);if(high || low==0xffffffffu || low>0x7fffffffu)return 0;*n=(D3U32)low;return 1;}
static int read_at(F f,D3U32 p,D3U8 *d,D3U32 n){DWORD got;D3U32 done=0;if(SetFilePointer(f,(LONG)p,0,FILE_BEGIN)==0xffffffffu)return 0;while(done<n){if(!ReadFile(f,d+done,n-done,&got,0) || !got)return 0;done+=got;}return 1;}
static int exists(const char *p){DWORD x=GetFileAttributesA(p);return x==0xffffffffu ? 0 : (x&FILE_ATTRIBUTE_DIRECTORY)?2:1;}
static int platform_move_file(const char *a,const char *b){return MoveFileA(a,b)!=0;}
static void remove_file(const char *p){DeleteFileA(p);}
static int same_file_name(const char *a,const char *b){return lstrcmpiA(a,b)==0;}
static int make_temp(const char *dir,char out[260]){return GetTempFileNameA(dir,"D3E",0,out)!=0;}
static int write_temp(const char *path,const D3Buffer *out){
    F f=CreateFileA(path,GENERIC_WRITE,0,0,TRUNCATE_EXISTING,FILE_ATTRIBUTE_NORMAL,0);D3U32 done=0;DWORD put;int ok=1;
    if(f==BAD_FILE)return 0;while(done<out->size){if(!WriteFile(f,out->data+done,out->size-done,&put,0) || !put){ok=0;break;}done+=put;}if(ok && !FlushFileBuffers(f))ok=0;close_file(f);return ok;
}
static void stamp(char *out){SYSTEMTIME t;GetLocalTime(&t);wsprintfA(out,"%04u%02u%02u-%02u%02u%02u",t.wYear,t.wMonth,t.wDay,t.wHour,t.wMinute,t.wSecond);}
#else
/* The same replacement policy is exercised by host tests without Windows. */
#include <stdio.h>
#include <stdlib.h>
#include <unistd.h>
#include <sys/stat.h>
#include <time.h>
typedef FILE *F;
#define BAD_FILE ((FILE*)0)
static F open_read(const char *p){return fopen(p,"rb");}
static void close_file(F f){if(f)fclose(f);}
static int file_size(F f,D3U32 *n){long s;if(fseek(f,0,SEEK_END))return 0;s=ftell(f);if(s<0 || s>2147483647L)return 0;*n=(D3U32)s;return 1;}
static int read_at(F f,D3U32 p,D3U8 *d,D3U32 n){return !fseek(f,(long)p,SEEK_SET) && fread(d,1,n,f)==n;}
static int exists(const char *p){struct stat s;if(stat(p,&s))return 0;return S_ISDIR(s.st_mode)?2:1;}
static int platform_move_file(const char *a,const char *b){if(link(a,b))return 0;if(unlink(a)){unlink(b);return 0;}return 1;}
static void remove_file(const char *p){unlink(p);}
static int same_file_name(const char *a,const char *b){return d3_string_equal(a,b);}
static int make_temp(const char *dir,char out[260]){int fd;d3_string(out,260,dir);d3_append(out,260,"/d3-edit-XXXXXX");fd=mkstemp(out);if(fd<0)return 0;close(fd);return 1;}
static int write_temp(const char *path,const D3Buffer *out){FILE *f=fopen(path,"wb");int ok;if(!f)return 0;ok=fwrite(out->data,1,out->size,f)==out->size;if(fflush(f) || fsync(fileno(f)))ok=0;if(fclose(f))ok=0;return ok;}
static void stamp(char *out){struct tm *t;time_t now=time(0);t=localtime(&now);strftime(out,32,"%Y%m%d-%H%M%S",t);}
#endif

#ifdef D3_TESTING
int d3_test_move_count,d3_test_fail_move_a,d3_test_fail_move_b;
#endif
static int move_file(const char *a,const char *b){
#ifdef D3_TESTING
    d3_test_move_count++;
    if(d3_test_move_count==d3_test_fail_move_a || d3_test_move_count==d3_test_fail_move_b)return 0;
#endif
    return platform_move_file(a,b);
}

int d3_read_file(const char *path,D3Buffer *out,const char **error){
    F f=open_read(path);D3U32 size;out->data=0;out->size=0;*error=0;
    if(f==BAD_FILE){*error=T(FILE_OPEN);return 0;}
    if(!file_size(f,&size) || size>D3_MAX_SAVE || size<600){close_file(f);*error=T(FILE_SIZE);return 0;}
    out->data=(D3U8*)d3_alloc(size);if(!out->data){close_file(f);*error=T(OUT_OF_MEMORY);return 0;}
    if(!read_at(f,0,out->data,size)){d3_free(out->data);out->data=0;close_file(f);*error=T(FILE_READ);return 0;}
    out->size=size;close_file(f);return 1;
}
static int original_matches(const char *source,const D3U8 hash[32]){
    D3Buffer now;D3U8 digest[32];const char *error;if(!d3_read_file(source,&now,&error))return 0;d3_sha256(now.data,now.size,digest);d3_free(now.data);return d3_equal(digest,hash,32);
}
static void destination_directory(const char *path,char dir[D3_PATH]) {
    D3U32 i;

    d3_string(dir,D3_PATH,path);
    for(i=d3_length(dir);i>0;i--)
        if(dir[i-1]=='/' || dir[i-1]=='\\')
            break;

    if(i==0)
        d3_string(dir,D3_PATH,".");
    else if(i==1 || (i==3 && dir[1]==':'))
        dir[i]=0;
    else
        dir[i-1]=0;
}

static int move_to_backup(const char *destination,D3WriteReport *report) {
    char date[32],suffix[16];
    D3U32 i;
    stamp(date);
    for(i=0;i<1000;i++) {
        d3_string(report->backup,D3_PATH,destination);
        d3_append(report->backup,D3_PATH,".bak-");
        d3_append(report->backup,D3_PATH,date);
        d3_append(report->backup,D3_PATH,"-");
        d3_format_u32(suffix,i);
        d3_append(report->backup,D3_PATH,suffix);
        if(!exists(report->backup))
            break;
    }
    if(i==1000 || !move_file(destination,report->backup)) {
        report->error=T(BACKUP_FAILED);
        report->backup[0]=0;
        return 0;
    }
    return 1;
}

static int install_temporary_file(const char *destination,const char *temp,int replacing,D3WriteReport *report) {
    if(replacing && !move_to_backup(destination,report)) return 0;
    if(move_file(temp,destination))
        return 1;

    if(replacing && !move_file(report->backup,destination)) {
        d3_string(report->recovery,D3_PATH,report->backup);
        report->error=T(ROLLBACK_FAILED);
    } else {
        report->backup[0]=0;
        report->error=replacing?T(REPLACEMENT_FAILED):T(MOVE_FAILED);
    }
    return 0;
}

int d3_write_file(const char *source,const D3U8 hash[32],const char *destination,const D3Game *original,const D3Options *requested,const D3Buffer *out,D3WriteReport *report){
    char temp[260],dir[260];D3U32 len;int replacing,same;D3Game *check;
    d3_zero(report,sizeof(*report));temp[0]=0;
    check=(D3Game*)d3_alloc(sizeof(*check));if(!check){report->error=T(OUT_OF_MEMORY);return 0;}
    if(!d3_parse(check,out->data,out->size)){report->error=T(SAVE_INVALID);d3_free(check);return 0;}
    if(!d3_verify_edit(original,requested,check)){report->error=T(EDIT_INTEGRITY);d3_free(check);return 0;}
    d3_free(check);
    len=d3_length(destination);if(!len || len>200){report->error=T(DESTINATION_PATH);return 0;}
    same=same_file_name(source,destination);if(same && !original_matches(source,hash)){report->error=T(SOURCE_CHANGED);return 0;}
    replacing=exists(destination);if(replacing==2){report->error=T(DESTINATION_DIRECTORY);return 0;}
    destination_directory(destination,dir);
    if(!make_temp(dir,temp)){report->error=T(TEMP_FAILED);return 0;}
    if(!write_temp(temp,out)){report->error=T(WRITE_FAILED);goto failure;}
    /* The original is checked again immediately before its first rename. */
    if(same && !original_matches(source,hash)){report->error=T(SOURCE_CHANGED_WHILE_WRITING);goto failure;}
    if(!install_temporary_file(destination,temp,replacing,report))goto failure;
    return 1;
failure:
    if(temp[0])remove_file(temp);return 0;
}

typedef int (*TableReader)(D3Buffer *table,void *context,const char **error);

static int table_at(F file,D3U32 pos,D3U32 size,TableReader consume,void *context,const char **error) {
    D3Buffer table;
    int ok;

    if(size>64u*1024u*1024u) {
        *error=T(TABLE_TOO_LARGE);
        return 0;
    }

    table.size=size;
    table.data=d3_alloc(size);
    if(!table.data) {
        *error=T(OUT_OF_MEMORY);
        return 0;
    }

    if(!read_at(file,pos,table.data,size)) {
        d3_free(table.data);
        *error=T(TABLE_READ);
        return 0;
    }

    ok=consume(&table,context,error);
    d3_free(table.data);
    return ok;
}

/* A named lookup reads only that HOG2 entry. The limits reader visits all GAM
   entries, applying the base table before mission and add-on tables. */
static int game_tables(const char *path,const char *entry_name,TableReader consume,
                       void *context,const char **error) {
    F file=open_read(path);
    D3U32 size,count,offset,index,i,pos,length,n,selected_pos=0,selected_size=0;
    D3U8 head[12],entry[48];
    char name[37];
    int pass,base,ok=0;

    *error=0;
    if(file==BAD_FILE) {
        *error=T(DATA_OPEN);
        return 0;
    }

    if(!file_size(file,&size) || size<5 || !read_at(file,0,head,4)) {
        *error=T(DATA_FILE_SIZE);
        goto done;
    }
    if(!d3_equal(head,"HOG2",4)) {
        ok=table_at(file,0,size,consume,context,error);
        goto done;
    }

    if(size<sizeof(head) || !read_at(file,4,head+4,8)) {
        *error=T(ARCHIVE_HEADER);
        goto done;
    }
    count=d3_u32(head+4);
    offset=d3_u32(head+8);
    if(count>1000000 || offset>size || count*48>offset) {
        *error=T(ARCHIVE_HEADER);
        goto done;
    }
    index=offset-count*48;
    if(index!=68 && index!=72) {
        *error=T(ARCHIVE_INDEX);
        goto done;
    }

    for(pass=0;pass<(entry_name?1:2);pass++) {
        pos=offset;
        for(i=0;i<count;i++) {
            if(!read_at(file,index+i*48,entry,48)) {
                *error=T(ARCHIVE_INDEX_TRUNCATED);
                goto done;
            }

            d3_copy(name,entry,36);
            name[36]=0;
            length=d3_u32(entry+40);
            if(pos>size || length>size-pos) {
                *error=T(ARCHIVE_ENTRY);
                goto done;
            }

            if(entry_name) {
                if(!selected_pos && d3_string_iequal(name,entry_name)) {
                    selected_pos=pos;
                    selected_size=length;
                }
            } else {
                n=d3_length(name);
                base=d3_string_iequal(name,"Table.gam");
                if(n>=4 && d3_string_iequal(name+n-4,".gam") && (pass==0 ? base : !base)) {
                    if(!table_at(file,pos,length,consume,context,error))
                        goto done;
                }
            }
            pos+=length;
        }
    }

    ok=!selected_pos || table_at(file,selected_pos,selected_size,consume,context,error);
done:
    close_file(file);
    return ok;
}

typedef struct {
    const char *ship;
    D3U16 caps[21];
    int found;
} LimitReader;

static int read_limits(D3Buffer *table,void *context,const char **error) {
    LimitReader *limits=context;
    return d3_limits_table(table->data,table->size,limits->ship,limits->caps,&limits->found,error);
}

int d3_load_limits_file(const char *path,const char *ship,D3U16 caps[21],const char **error) {
    LimitReader limits;
    limits.ship=ship;
    limits.found=0;

    if(!game_tables(path,0,read_limits,&limits,error))
        return 0;
    if(!limits.found) {
        *error=T(NO_LIMITS_DEFINITION);
        return 0;
    }

    d3_copy(caps,limits.caps,sizeof(limits.caps));
    return 1;
}

static int keep_table(D3Buffer *table,void *context,const char **error) {
    D3Buffer *result=context;
    (void)error;

    *result=*table;
    table->data=0;
    return 1;
}

static int required_table(const char *path,const char *entry,D3Buffer *table,const char **error) {
    if(!game_tables(path,entry,keep_table,table,error))
        return 0;
    if(!table->data) {
        *error=T(MOD_TABLE_MISSING);
        return 0;
    }
    return 1;
}

static int sibling_file(const char *reference,const char *name,char path[D3_PATH]) {
    D3U32 prefix=d3_length(reference);

    while(prefix && reference[prefix-1]!='/' && reference[prefix-1]!='\\')
        prefix--;
    if(prefix+d3_length(name)>=D3_PATH)
        return 0;

    d3_copy(path,reference,prefix);
    d3_string(path+prefix,D3_PATH-prefix,name);
    return 1;
}

int d3_mod_game_data_path(const char *folder,char path[D3_PATH]) {
    const char archive[]="d3.hog";
    D3U32 length=d3_length(folder);
    int needs_separator=length && folder[length-1]!='\\' && folder[length-1]!='/';

    path[0]=0;
    if(!length || length+needs_separator+sizeof(archive)>D3_PATH)
        return 0;

    d3_string(path,D3_PATH,folder);
    if(needs_separator) {
#ifdef _WIN32
        d3_append(path,D3_PATH,"\\");
#else
        d3_append(path,D3_PATH,"/");
#endif
    }
    d3_append(path,D3_PATH,archive);
    if(exists(path)==1)
        return 1;

    path[0]=0;
    return 0;
}

int d3_mod_destination(const char *game,char path[D3_PATH]) {
    path[0]=0;
    return *game && sibling_file(game,"extra.gam",path);
}

static int find_archive_extra(const char *game,D3Buffer *table,char source[D3_PATH],const char **error) {
    const char *archives[]={"extra13.hog","merc.hog","extra1.hog","d3.hog"};
    char path[D3_PATH];
    int i;
    D3U32 length;

    /* HOGs are searched in reverse of the game's open order. */
    for(i=0;i<4;i++) {
        if(!sibling_file(game,archives[i],path))
            continue;
        if((i==1 || i==2) && exists(path)!=1 && !sibling_file(game,"extra.hog",path))
            continue;

        if(exists(path)==1 && !game_tables(path,"extra.gam",keep_table,table,error))
            return 0;
        if(table->data) {
            d3_string(source,D3_PATH,path);
            return 1;
        }
    }

    length=d3_length(game);
    if(length>=4 && d3_string_iequal(game+length-4,".hog")) {
        if(!game_tables(game,"extra.gam",keep_table,table,error))
            return 0;
        if(table->data)
            d3_string(source,D3_PATH,game);
    }

    return 1;
}

int d3_find_mod_template(const char *game,char source[D3_PATH],const char **error) {
    D3Buffer extra={0,0};
    int ok;

    source[0]=0;
    *error=0;
    if(!*game || (d3_mod_destination(game,source) && exists(source)==1))
        return 1;

    source[0]=0;
    ok=find_archive_extra(game,&extra,source,error);
    d3_free(extra.data);
    return ok;
}

int d3_read_mod_file(const char *game,const char *source,D3ModChoice choices[D3_MOD_SHIPS],
                     D3ModInfo sounds[D3_MOD_SHIPS],const char **error) {
    D3Buffer base={0,0},extra={0,0},original={0,0};
    char archive[D3_PATH];
    D3U32 length=source ? d3_length(source) : 0;
    int ok=0;

    if(source && *source && !required_table(source,"extra.gam",&extra,error))
        goto done;
    if(sounds && game && *game && !game_tables(game,"Table.gam",keep_table,&base,error))
        goto done;

    if(sounds && game && *game && length>=4 && d3_string_iequal(source+length-4,".gam") &&
       !find_archive_extra(game,&original,archive,error)) goto done;
    ok=d3_read_mod_configuration(&base,&extra,&original,choices,sounds,error);
done:
    d3_free(original.data);
    d3_free(base.data);
    d3_free(extra.data);
    return ok;
}

static int load_weapon_mod(const char *game_path,const char *extra_path,const char *destination,
                           const D3Buffer *previous,const D3ModChoice choices[D3_MOD_SHIPS],
                           float energy,D3Buffer *out,const char **error) {
    D3Buffer base={0,0},extra={0,0},standard={0,0};
    char source[D3_PATH];
    int ok=0,from_destination,i,check_salvos=0;

    d3_zero(out,sizeof(*out));
    if(!required_table(game_path,"Table.gam",&base,error))
        goto done;

    if(!extra_path || !*extra_path)
        extra_path=previous || exists(destination)==1?destination:0;

    from_destination=extra_path && same_file_name(destination,extra_path);
    if(previous && from_destination) {
        extra=*previous;
    } else if(extra_path) {
        if(!required_table(extra_path,"extra.gam",&extra,error))
            goto done;
    } else if(!find_archive_extra(game_path,&extra,source,error)) {
        goto done;
    }

    for(i=0;i<D3_MOD_SHIPS;i++)
        if(choices[i].restore_salvos || choices[i].salvos) check_salvos=1;
    if((from_destination || (check_salvos && extra_path)) && !find_archive_extra(game_path,&standard,source,error))
        goto done;

    ok=d3_build_weapon_mod(&base,&extra,&standard,from_destination,choices,energy,out,error);

done:
    if(!previous || extra.data!=previous->data)
        d3_free(extra.data);
    d3_free(base.data);
    d3_free(standard.data);
    return ok;
}

int d3_load_weapon_mod(const char *game_path,const char *extra_path,const D3ModChoice choices[D3_MOD_SHIPS],
                       float energy,D3Buffer *out,const char **error) {
    char destination[D3_PATH];
    d3_mod_destination(game_path,destination);
    return load_weapon_mod(game_path,extra_path,destination,0,choices,energy,out,error);
}

static int read_mod_snapshot(const char *path,D3Buffer *previous,const char **error) {
    F file=open_read(path);
    D3U32 size;
    int ok=0;

    if(file==BAD_FILE) {
        *error=T(DATA_OPEN);
        return 0;
    }
    if(file_size(file,&size))
        ok=table_at(file,0,size,keep_table,previous,error);
    else
        *error=T(DATA_FILE_SIZE);
    close_file(file);
    return ok;
}

static int mod_snapshot_matches(const char *path,const D3Buffer *previous) {
    F file=open_read(path);
    D3U8 buffer[4096];
    D3U32 size,pos,count;
    int ok=0;

    if(file==BAD_FILE)
        return 0;
    if(file_size(file,&size) && size==previous->size) {
        for(pos=0;pos<size;pos+=count) {
            count=size-pos<sizeof(buffer)?size-pos:sizeof(buffer);
            if(!read_at(file,pos,buffer,count) || !d3_equal(previous->data+pos,buffer,count))
                break;
        }
        ok=pos==size;
    }
    close_file(file);
    return ok;
}

static int write_mod_file(const char *destination,const D3Buffer *out,const D3Buffer *previous,D3WriteReport *report) {
    char temp[D3_PATH],dir[D3_PATH];
    int target_type=exists(destination);

    if(!*destination || d3_length(destination)>=D3_PATH) {
        report->error=T(DESTINATION_PATH);
        return 0;
    }
    if(target_type==2 || (target_type==1 && !previous)) {
        report->error=T(MOD_DESTINATION_EXISTS);
        return 0;
    }

    destination_directory(destination,dir);
    if(!make_temp(dir,temp)) {
        report->error=T(TEMP_FAILED);
        return 0;
    }
    if(!write_temp(temp,out)) {
        report->error=T(WRITE_FAILED);
        goto failure;
    }
    if(previous && !mod_snapshot_matches(destination,previous)) {
        report->error=T(MOD_DESTINATION_CHANGED);
        goto failure;
    }
    if(!install_temporary_file(destination,temp,previous!=0,report))
        goto failure;

    return 1;
failure:
    remove_file(temp);
    return 0;
}

int d3_write_mod_file(const char *destination,const D3Buffer *out,const char **error) {
    D3WriteReport report;
    int ok;

    d3_zero(&report,sizeof(report));
    ok=write_mod_file(destination,out,0,&report);
    *error=report.error;
    return ok;
}

int d3_install_weapon_mod(const char *game_path,const char *extra_path,const D3ModChoice choices[D3_MOD_SHIPS],
                          float energy,D3WriteReport *report) {
    char destination[D3_PATH];
    D3Buffer previous={0,0},out={0,0};
    int ok=0;

    d3_zero(report,sizeof(*report));
    if(!d3_mod_destination(game_path,destination) || d3_length(destination)>200) {
        report->error=T(DESTINATION_PATH);
        return 0;
    }

    if(exists(destination)==1 && !read_mod_snapshot(destination,&previous,&report->error))
        goto done;

    if(load_weapon_mod(game_path,extra_path,destination,previous.data?&previous:0,choices,energy,&out,&report->error))
        ok=write_mod_file(destination,&out,previous.data?&previous:0,report);

done:
    d3_free(out.data);
    d3_free(previous.data);
    return ok;
}

/* Match exactly the two formats emitted by the editors. A wildcard or a
   prefix match would also pick up .cnt files, arbitrary copies and exports. */
static int digits(const char *s,int n) {
    int value=0;
    while(n--) {
        if(*s<'0' || *s>'9') return -1;
        value=value*10+*s++-'0';
    }
    return value;
}

static int backup_stamp(const char *s) {
    static const int days[]={0,31,28,31,30,31,30,31,31,30,31,30,31};
    int year=digits(s,4),month=digits(s+4,2),day=digits(s+6,2);
    int hour=digits(s+9,2),minute=digits(s+11,2),second=digits(s+13,2);
    int leap=year%4==0 && (year%100!=0 || year%400==0);
    return s[8]=='-' && s[15]=='-' && year>0 && month>=1 && month<=12 &&
           day>0 && day<=days[month]+(month==2 && leap) &&
           hour>=0 && hour<=23 && minute>=0 && minute<=59 && second>=0 && second<=59;
}

int d3_managed_name(const char *name,int mod) {
    int base=mod?9:8,n=(int)d3_length(name)-base,i;
    char prefix[10];
    const char *tail;
    if(n<0) return 0;
    d3_string(prefix,mod?10:6,name);
    if(mod ? !d3_string_iequal(prefix,"extra.gam") :
             (!d3_string_iequal(prefix,"saveg") || digits(name+5,3)<0)) return 0;
    if(n==0) return D3_ACTIVE;
    if((n<22 || n>24) && n!=31) return 0;
    d3_string(prefix,6,name+base);
    if(!d3_string_iequal(prefix,".bak-") || !backup_stamp(name+base+5)) return 0;
    tail=name+base+21;
    if(n<=24) return (n==22 || *tail!='0') && digits(tail,n-21)>=0 ? D3_BACKUP : 0;
    if(digits(tail,3)<0 || tail[3]!='-') return 0;
    for(i=4;i<10;i++) {
        char c=tail[i];
        if(!(c>='0' && c<='9') && !(c>='a' && c<='f') && !(c>='A' && c<='F')) return 0;
    }
    return D3_BACKUP;
}

static int regular_file(const char *path) {
#ifdef _WIN32
    DWORD attr=GetFileAttributesA(path);
    return attr!=INVALID_FILE_ATTRIBUTES && !(attr&(FILE_ATTRIBUTE_DIRECTORY|FILE_ATTRIBUTE_REPARSE_POINT));
#else
    struct stat st;
    return !lstat(path,&st) && S_ISREG(st.st_mode);
#endif
}

static int validate_managed_file(const char *path,int mod,const char **error) {
    D3Buffer data={0,0};
    int ok;
    if(mod) {
        if(!read_mod_snapshot(path,&data,error)) return 0;
        ok=d3_valid_mod_backup(&data,error);
    } else {
        D3Game *parsed;
        if(!d3_read_file(path,&data,error)) return 0;
        parsed=d3_alloc(sizeof(*parsed));
        ok=parsed && d3_parse(parsed,data.data,data.size);
        if(!ok) *error=parsed ? T(SAVE_INVALID) : T(OUT_OF_MEMORY);
        d3_free(parsed);
    }
    d3_free(data.data);
    return ok;
}

int d3_can_uninstall_mod(const char *path) {
    const char *error=0;
    return regular_file(path) && validate_managed_file(path,1,&error);
}

/* Both renames are in the same directory. Never delete the selected backup
   on failure: install_temporary_file only moves, and rolls back when possible. */
int d3_manage_file(const char *path,int mod,int action,int had_active,D3WriteReport *report) {
    char active[D3_PATH];
    D3U32 pos=d3_length(path);
    d3_zero(report,sizeof(*report));
    report->error=T(MANAGER_CHANGED);
    if(pos>=D3_PATH) return 0;
    while(pos && path[pos-1]!='/' && path[pos-1]!='\\') pos--;
    if(!pos || !action || d3_managed_name(path+pos,mod)!=action || !regular_file(path)) return 0;
    if(pos+(mod?9:8)>200) {report->error=T(DESTINATION_PATH);return 0;}
    d3_string(active,pos+(mod?10:9),path);
    report->error=0;
    /* Recheck the loose mod after confirmation, even for the active file. */
    if((mod || action==D3_BACKUP) && !validate_managed_file(path,mod,&report->error)) return 0;
    if(action==D3_ACTIVE) return move_to_backup(active,report);
    if(had_active ? !regular_file(active) : exists(active)) {report->error=T(MANAGER_CHANGED);return 0;}
    return install_temporary_file(active,path,had_active,report);
}
