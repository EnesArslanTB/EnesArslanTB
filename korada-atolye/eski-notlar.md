# KORADA – working notes (scratch)
- Original game (not a Rust clone): 1930s volcanic island "Korada", ash storms, ember stones, lighthouse goal, masked raiders "Külcüler".
- Host rules: publish .js .json .webp .jpg .wasm .css .html .mp3/.wav ok; .bin/.glb/.ktx2/.dat refused (415). ES modules + importmap + blob workers + wasm + IndexedDB ok.
- Check look: $S/look.sh <dir or html>  (real viewer emulator, webgl works in it)
- Libs in $S/npm/node_modules (three 0.188). Blender python: $S/bl/bin/python (bpy 4.5.9 LTS)
- Sources (CC0): Poly Haven API, MakeHuman/MPFB2, Mesh2Motion under $S/src
- Final code goes to /home/user/EnesArslanTB/korada on branch claude/modest-mccarthy-wzn941
- User models: hero (RTC7d.fbx), wolf (zip), bear + deer (zips 2). Bear/deer converted by pipe/userbd.py (true bind via clusters), wolf by userwolf.py. Beast texture array b_a/b_n: 0 wolf coat,1 wolf fur card(alpha),2 wolf misc,3 bear,4 deer. boar+goat are vertex coloured (no uv).

## 2026-12-27 20:40 UTC – outfits
User sent rust-nomad.zip and rust-scientist-blue.zip ("sets in this style, put these in with very few changes"). They are Rust's own ripped outfits: NOT used, told the user. Original sets instead (visible on the hero in third person + inventory):
- Yörük takımı: posu (scarf + brass goggles, bas), kepenek (stiff felt shepherd cloak with own kilim motifs, govde), dolak (leg wraps + boots, ayak), kilim heybe. Warm.
- Krater takımı: kmigfer (round copper helmet with porthole, bas+yuz, filter), ktulum (sealed sea-green waxed canvas suit, copper rings, chest box, hose, back cylinders, govde), kcizme (ayak). Heat + gas. Plant guards wear it too ("Santral nöbetçileri").
Do not look at / copy the supplied outfits' shapes, textures or colours.
live version 1798414478-e1c0 (23:34 UTC)
- 03:24 UTC: live version 1798428246-a069 (camp + faces + boats + marti)
