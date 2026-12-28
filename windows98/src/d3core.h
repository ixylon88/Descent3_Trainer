/* SPDX-License-Identifier: GPL-3.0-or-later
 * Format: DescentDevelopers/Descent3 d3-historical
 * commit 84e25b0b411284bad57b34f50fd976f1a8a2367f.
 * Format/declaration provenance: Copyright (C) 2024 Parallax Software.
 */
#ifndef D3_CORE_H
#define D3_CORE_H

typedef unsigned char D3U8;
typedef unsigned short D3U16;
typedef unsigned int D3U32;
typedef int D3I32;
typedef char D3AssertU32[(sizeof(D3U32)==4) ? 1 : -1];
typedef char D3AssertFloat[(sizeof(float)==4) ? 1 : -1];

#define D3_MAX_SAVE (32u*1024u*1024u)
#define D3_MAX_ITEMS 10
#define D3_STRING 512
#define D3_PLAYER_SIZE 496
#define D3_WEAPON_COUNT 20
#define D3_SECONDARY_WEAPON_COUNT (D3_WEAPON_COUNT-10)
#define D3_CARGO_TYPES 2
#define D3_COUNTERMEASURE_TYPES 5
#define D3_STANDARD_SHIPS 3
#define D3_MOD_SHIPS (D3_STANDARD_SHIPS+1)
#define D3_BLACK_PYRO "Black Pyro"
#define D3_GUIDEBOT_POWERUPS 5
#define D3_GUIDEBOT_MAX_COUNT 127

typedef struct {
    const char *key, *name, *pickup;
    int maximum;
} D3Supply;

typedef struct {
    D3U32 start, end;
    D3I32 type, original_type, id, original_id, flags, count, iflags;
    char description[D3_STRING], icon[D3_STRING], name[D3_STRING];
} D3Item;
typedef struct {
    D3U32 start, end;
    int count, selected;
    D3Item items[D3_MAX_ITEMS];
} D3Inventory;
typedef struct {
    D3U32 start, end, handle, shield, effect_record, effect, battery;
    int id, type, dummy_type, has_effect, batteries;
} D3Object;
typedef struct {
    D3U32 offset;
    float shields;
    char name[8];
    int chatter;
    D3U8 counts[D3_GUIDEBOT_POWERUPS];
} D3GuideBot;
typedef enum {D3_BOT_AVAILABLE,D3_BOT_NO_DEFINITION,D3_BOT_NO_SCRIPT,D3_BOT_UNVERIFIED,D3_BOT_MULTIPLE} D3GuideBotStatus;
typedef struct {
    const D3U8 *data;
    D3U32 size, player, map, map_count;
    int version, level, highest_room, ship_count;
    int cooler_id, converter_id, quad_id;
    int guidebot_id, guidebot_red_id;
    int cargo_ids[D3_CARGO_TYPES];
    int countermeasure_ids[D3_COUNTERMEASURE_TYPES], countermeasure_pickups[D3_COUNTERMEASURE_TYPES];
    char description[32], mission[D3_STRING], callsign[20];
    char ships[128][128];
    D3Object object;
    D3GuideBot guidebot;
    D3GuideBotStatus bot_status;
    D3Inventory inventory, countermeasures;
    const char *error;
} D3Game;
typedef struct {
    float energy, shields, afterburner;
    D3I32 score;
    int lives, primary, secondary;
    D3U8 owned[D3_WEAPON_COUNT];
    D3U16 ammo[D3_WEAPON_COUNT];
    /* -1 keeps the saved state, 0 disables, and 1 enables. */
    int god, cloak, rapid_fire, cooler, converter, quad;
    int reveal_map;
    /* -1 keeps the saved count, 0 removes the entry. */
    int cargo_counts[D3_CARGO_TYPES], countermeasure_counts[D3_COUNTERMEASURE_TYPES];
    /* Weapon definition ID, or -1 to keep the saved selection. */
    int active_countermeasure_weapon_id;
    D3U8 unlock_ships[D3_STANDARD_SHIPS];
    D3U8 unlock_black_pyro, prefer_black_pyro;
    int rename_guidebot, guidebot_chatter, guidebot_counts[D3_GUIDEBOT_POWERUPS];
    char guidebot_name[8];
} D3Options;
typedef struct {
    D3U8 *data;
    D3U32 size;
} D3Buffer;

#define D3_SALVO_COUNT 18
enum {D3_TRIPLE_OMEGA=1, D3_PAIR_HOMING=2, D3_PAIR_CONCUSSION=4,
      D3_PAIR_FRAG=8, D3_PAIR_NAPALM=16, D3_MAGNUM_FOUR=32, D3_TRIPLE_NAPALM=64,
      D3_FOUR_HOMING=128, D3_FOUR_FRAG=256, D3_FOUR_NAPALM=512,
      D3_PYRO_MICROWAVE=1024, D3_PHOENIX_MICROWAVE=2048, D3_MAGNUM_MICROWAVE=4096, D3_BLACK_MICROWAVE=8192,
      D3_TRIPLE_FUSION=16384, D3_DOUBLE_VAUSS=32768, D3_MAGNUM_SUPER=65536, D3_BLACK_PLASMA=131072};
#define D3_MICROWAVES (D3_PYRO_MICROWAVE|D3_PHOENIX_MICROWAVE|D3_MAGNUM_MICROWAVE|D3_BLACK_MICROWAVE)
#define D3_ENERGY_PATTERNS (D3_TRIPLE_OMEGA|D3_MICROWAVES|D3_TRIPLE_FUSION|D3_MAGNUM_SUPER|D3_BLACK_PLASMA)

typedef struct {
    int weapon; /* -1 keeps the ship's current Laser slot. */
    int quad_without_upgrade;
    float energy; /* Zero uses the shared energy cost. */
    int use_secondary_firing_sound;
    int can_enable_secondary_firing_sound;
    int salvos, restore_salvos;
    /* Values follow the flag order. An unset bit retains the saved cost
       or uses the suggested cost for a new pattern. Zero is a valid cost. */
    int cost_mask;
    float salvo_costs[D3_SALVO_COUNT];
} D3ModChoice;

typedef struct {
    char names[D3_SECONDARY_WEAPON_COUNT][D3_STRING];
    int available, built_in;
    float original_microwave_cost;
} D3ModInfo;

extern const D3Supply d3_cargo_items[D3_CARGO_TYPES];
extern const D3Supply d3_countermeasure_types[D3_COUNTERMEASURE_TYPES];
extern const char *const d3_standard_ships[D3_STANDARD_SHIPS];
void *d3_alloc(D3U32 bytes);
void d3_free(void *pointer);
void d3_zero(void *pointer,D3U32 bytes);
void d3_copy(void *dest,const void *source,D3U32 bytes);
int d3_equal(const void *a,const void *b,D3U32 bytes);
D3U32 d3_length(const char *text);
int d3_string_equal(const char *a,const char *b);
int d3_string_iequal(const char *a,const char *b);
void d3_string(char *dest,D3U32 capacity,const char *source);
void d3_append(char *dest,D3U32 capacity,const char *source);
D3U16 d3_u16(const D3U8 *data);
D3U32 d3_u32(const D3U8 *data);
float d3_float(const D3U8 *data);
void d3_put16(D3U8 *data,D3U16 value);
void d3_put32(D3U8 *data,D3U32 value);
void d3_put_float(D3U8 *data,float value);
int d3_finite(float value);
int d3_parse(D3Game *game,const D3U8 *data,D3U32 size);
void d3_current(const D3Game *game,D3Options *options);
int d3_has_item(const D3Game *game,int id);
/* Negative results explain why the supply cannot safely be edited. */
enum {D3_SUPPLY_NO_DEFINITION=-1,D3_SUPPLY_AMBIGUOUS=-2,D3_SUPPLY_NO_PICKUP=-3};
int d3_supply_count(const D3Game *game,int countermeasure,int index);
const char *d3_ship(const D3Game *game);
D3U32 d3_ship_permissions(const D3Game *game);
D3U32 d3_ship_permission_bit(const D3Game *game,const char *name);
int d3_prefers_black_pyro(const D3Game *game);
int d3_god(const D3Game *game);
int d3_cloak(const D3Game *game);
int d3_rapid_fire(const D3Game *game);
int d3_quad(const D3Game *game);
int d3_verify_edit(const D3Game *original,const D3Options *requested,const D3Game *proposed);
int d3_edit(D3Game *game,const D3Options *options,D3Buffer *out);
/* A table can be valid without containing the requested ship. */
int d3_limits_table(const D3U8 *data,D3U32 size,const char *ship,D3U16 caps[21],int *found,const char **error);
const char *d3_mod_ship_name(int index);
int d3_valid_mod_backup(const D3Buffer *table,const char **error);
int d3_read_mod_configuration(const D3Buffer *base,const D3Buffer *extra,const D3Buffer *original_extra,
                              D3ModChoice choices[D3_MOD_SHIPS],
                              D3ModInfo sounds[D3_MOD_SHIPS],const char **error);
int d3_build_weapon_mod(const D3Buffer *base,const D3Buffer *extra,const D3Buffer *original_extra,int restore_laser,
                        const D3ModChoice choices[D3_MOD_SHIPS],
                        float energy,D3Buffer *out,const char **error);
void d3_sha256(const D3U8 *data,D3U32 size,D3U8 digest[32]);
int d3_parse_laser_energy(const char *text,float *cost);
int d3_parse_salvo_cost(int mode,const char *text,float *value);
void d3_format_input(char *dest,float value);
int d3_player_number(const char *text,int afterburner,float *value);
void d3_localize_number(char *text);
int d3_number(const char *text,float *value);
int d3_integer(const char *text,D3I32 minimum,D3I32 maximum,D3I32 *value);
void d3_format_u32(char *dest,D3U32 value);
void d3_format_i32(char *dest,D3I32 value);
void d3_format_float(char *dest,float value);
#endif
