set -e
cd "$(dirname "$0")"
python3 gen_world_basics.py && python3 gen_chars.py && python3 gen_abilities.py && python3 gen_items.py && python3 gen_monsters.py && python3 gen_crafting.py && python3 gen_world.py && python3 gen_npcs.py && python3 gen_story.py && python3 gen_texts.py && python3 gen_post.py
