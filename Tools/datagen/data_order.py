"""Kolejność wpisów składanych z kilku źródeł danych gry."""

from collections import defaultdict


def move_before(entries, keys, before=None, field="id"):
    moved = defaultdict(list)
    for entry in entries:
        if entry[field] in keys:
            moved[entry[field]].append(entry)
    entries[:] = [entry for entry in entries if entry[field] not in moved]
    index = len(entries) if before is None else next(
        index for index, entry in enumerate(entries) if entry[field] == before
    )
    entries[index:index] = [entry for key in keys for entry in moved[key]]


def apply(load, save):
    dialogues = load("dialogues")
    move_before(dialogues, ("dlg_forester_liriel",), "dlg_vexra")
    move_before(dialogues, ("dlg_quartermaster_irmina",), "dlg_bounty_hunter_edren")
    smith = next(dialogue for dialogue in dialogues if dialogue["id"] == "role_smith")
    move_before(smith["nodes"], ("ith_where", "ith_where_list", "ith_where_rare"))
    save("dialogues", dialogues)

    items = load("items")
    move_before(items, ("book_greater_healing",), "book_regen")
    move_before(items, (
        "silver_dagger", "silver_sword", "troll_hide_jacket", "rune_end", "vulture_note",
    ), "mushroom_glow")
    move_before(items, (
        "adept_robe", "lanar_priest_trousers", "pilgrim_hood", "fire_staff", "ice_staff",
        "wyvern_scale_jacket", "red_dragon_armor", "green_dragon_armor",
        "blue_dragon_armor", "white_dragon_armor", "sea_dragon_armor", "colossus_armor",
        "bone_club", "bone_dagger", "bone_spear", "bone_axe", "horn_shield",
        "horned_helm", "bone_armor", "rune_master_fire", "rune_master_ice",
        "rune_master_air", "rune_master_water", "rune_master_earth", "arrows_kurhaniec",
        "arrows_obsidian", "arrows_bodkin", "bolts_kurhaniec", "bolts_obsidian", "bolts_steel",
    ), "ancient_tusk")
    save("items", items)

    monsters = load("monsters")
    move_before(monsters, ("last_powdermaster",), "goblin_trader")
    move_before(monsters, ("bounty_hunter", "hunter_archer", "paladin"), "pokutnik_wiedoslaw")
    move_before(monsters, ("lanar_colossus_risen",), "gnatozerca")
    save("monsters", monsters)

    npcs = load("npcs")
    move_before(npcs, ("quartermaster_irmina",), "bounty_hunter_edren")
    save("npcs", npcs)

    quests = load("quests")
    move_before(quests, ("sq_front_convoy",), "sq_head_price")
    save("quests", quests)

    recipes = load("recipes")
    move_before(recipes, (
        "r_rune_ember", "r_rune_frost", "r_rune_storm", "r_rune_edge", "r_rune_blood",
        "r_rune_guard", "r_rune_hearth", "r_rune_life", "r_rune_endurance", "c_meat",
        "c_ration", "c_fish", "c_fish_soup", "c_date_sweets", "c_apple_compote",
        "c_lard_toast", "c_dried_meat", "c_broth", "c_morgras_soup", "thadwen_sun_balm",
        "f_silver_dagger", "f_silver_sword", "f_troll_hide_jacket", "r_rune_end",
    ), "f_arrows_kurhaniec")
    save("recipes", recipes)

    shops = load("shops")
    move_before(shops, ("smith_durvan",), "general")
    move_before(shops, ("smith_tharwern", "smith_drimhar"))
    stock_at_end = {
        "smith_durvan": ("throwing_knives", "arrows_bodkin", "bolts_steel"),
        "temple": ("pilgrim_hood", "adept_robe"),
        "elven": ("arrows_bodkin",),
        "academy": (
            "book_alchemy_dreams", "book_alchemy_night_work", "book_alchemy_antidotes",
            "book_alchemy_extremes", "book_alchemy_elemental_focus", "book_alchemy_dragon_essences",
        ),
    }
    for shop in shops:
        if shop["id"] in stock_at_end:
            move_before(shop["stock"], stock_at_end[shop["id"]], field="item")
    save("shops", shops)
