"""Generate clean, crisp, IP-safe standalone SVG assets for BlockyCraft & PixelArcade.

Writes 11 SVGs per theme into ArtSource/Themes/<PascalName>/:
  - 8 fruits (16x16 crispEdges, run-length merged <rect> spans, zero gridlines)
  - Basket_<Theme>.svg & BasketBack_<Theme>.svg (48x26 crispEdges, TRUE alpha=0 gaps)
  - Bg_<Theme>.svg (1080x1920 smooth sky gradient, crisp scenery, zero dithering/noise)

After running, convert to PNG via:
    python ArtSource/convert_svg_to_png.py BlockyCraft PixelArcade
"""

from __future__ import annotations

from pathlib import Path

ROOT = Path(__file__).resolve().parent / "Themes"


def grid_to_svg(
    rows: list[str],
    palette: dict[str, str],
    width: int,
    height: int,
    title: str = "",
    pixel_scale: int | None = None,
) -> str:
    """Convert an ASCII pixel grid into a crispEdges SVG with run-length merged <rect>s."""
    assert len(rows) == height, f"{title}: expected {height} rows, got {len(rows)}"
    ps_attr = f' data-pixel-scale="{pixel_scale}"' if pixel_scale is not None else ""
    lines = [
        f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {width} {height}" shape-rendering="crispEdges"{ps_attr}>'
    ]
    if title:
        lines.append(f"  <title>{title}</title>")

    for y, row in enumerate(rows):
        assert len(row) == width, f"{title} row {y}: expected {width} cols, got {len(row)} ({row!r})"
        x = 0
        while x < width:
            ch = row[x]
            if ch in (".", " "):
                x += 1
                continue
            color = palette[ch]
            x_end = x + 1
            while x_end < width and row[x_end] == ch:
                x_end += 1
            w = x_end - x
            lines.append(f'  <rect x="{x}" y="{y}" width="{w}" height="1" fill="{color}"/>')
            x = x_end

    lines.append("</svg>")
    return "\n".join(lines) + "\n"


def write_svg(theme: str, filename: str, content: str) -> None:
    out_dir = ROOT / theme
    out_dir.mkdir(parents=True, exist_ok=True)
    (out_dir / filename).write_text(content, encoding="utf-8")


# =============================================================================
# PACK A: BLOCKY CRAFT (Chunky handcrafted blocky voxel-inspired, IP-safe)
# ZERO fake bevel/gridlines between pixels. Hue-shifted 5-6 color palettes.
# =============================================================================

def build_blocky_craft() -> None:
    t = "BlockyCraft"

    # 1. Apple (14x14 @ 14x -> 196x196, chunky rounded block apple)
    apple_pal = {
        "O": "#5C1018",  # dark burgundy outline
        "S": "#9E1A2A",  # cool crimson shadow
        "M": "#DC2F34",  # vibrant red midtone
        "L": "#F55A4E",  # warm sunlit red
        "H": "#FFD4BA",  # crisp highlight dot
        "T": "#4A2C18",  # dark bark stem
        "t": "#7A4B2A",  # warm bark stem
        "G": "#285C24",  # leaf outline/shadow
        "g": "#5CB83C",  # leaf midtone
        "l": "#96DF52",  # leaf highlight
    }
    apple = [
        "................",
        "........GGG.....",
        ".......TglgG....",
        ".......tGGG.....",
        "....OOOOOOOOO...",
        "..OOLLLMMMMMSO..",
        ".OLLHHLLMMMMMSO.",
        ".OLHLLMMMMMMMSO.",
        ".OLLMMMMMMMMSSO.",
        ".OLMMMMMMMMMSSO.",
        ".OMMMMMMMMMSSO..",
        "..OMMMMMMMSSSO..",
        "...OMMMMMSSSO...",
        "....OSSSSSSO....",
        ".....OOOOOO.....",
        "................",
    ]
    write_svg(t, "Apple.svg", grid_to_svg(apple, apple_pal, 16, 16, "BlockyCraft Apple", pixel_scale=14))

    # 2. Banana (13x14 @ 14x -> 182x196, chunky stepped crescent)
    banana_pal = {
        "O": "#66450D",  # warm dark amber outline
        "S": "#B87D16",  # shaded ochre
        "M": "#F2BE24",  # bright yellow midtone
        "L": "#FFE05C",  # warm lemon highlight
        "H": "#FFF7C2",  # crisp cream glint
        "T": "#4A2E14",  # dark brown stem/tip
    }
    banana = [
        "................",
        "..........TT....",
        ".........TOOT...",
        ".........OMSO...",
        "........OLMSO...",
        "........OLMSO...",
        ".......OLMMSO...",
        "......OLHMMSO...",
        ".....OLLMMSSO...",
        "....OLLMMMSSO...",
        "...OLLMMMSSOO...",
        "..OLMMMMSOO.....",
        ".TTMMSSOOO......",
        ".TTOOOO.........",
        "................",
        "................",
    ]
    write_svg(t, "Banana.svg", grid_to_svg(banana, banana_pal, 16, 16, "BlockyCraft Banana", pixel_scale=14))

    # 3. Orange (13x14 @ 14x -> 182x196, chunky rounded-square tangerine)
    orange_pal = {
        "O": "#6E2B0C",
        "S": "#C44C14",
        "M": "#F27B1D",
        "L": "#FFA838",
        "H": "#FFE294",
        "T": "#4A2C18",
        "G": "#285C24",
        "g": "#5CB83C",
        "l": "#96DF52",
    }
    orange = [
        "................",
        "........GGG.....",
        ".......TglgG....",
        ".......TGGG.....",
        "....OOOOOOOO....",
        "...OLLLLMMMOO...",
        "..OLLHHLLMMMSO..",
        "..OLHLLMMMMMMSO.",
        "..OLLMMMMMMMMSO.",
        "..OLMMMMMMMMSSO.",
        "..OMMMMMMMMMSSO.",
        "..OMMMMMMMMSSO..",
        "...OMMMMMMSSO...",
        "...OSSSSSSSSO...",
        "....OOOOOOOO....",
        "................",
    ]
    write_svg(t, "Orange.svg", grid_to_svg(orange, orange_pal, 16, 16, "BlockyCraft Orange", pixel_scale=14))

    # 4. Watermelon (15x15 @ 14x -> 210x210, largest fruit — chunky blocky cube melon!)
    melon_pal = {
        "O": "#143B1C",  # deep forest outline
        "D": "#22662E",  # dark green stripe
        "M": "#3EA33E",  # midtone green
        "L": "#74D152",  # sunlit top-left band
        "H": "#B8F28A",  # crisp highlight glint
        "T": "#4A2C18",  # stem shadow
        "t": "#7A4B2A",  # stem highlight
    }
    melon = [
        ".......Tt.......",
        ".......TO.......",
        ".OOOOOOOOOOOOOO.",
        "OLLLLMMMDDMMMDO.",
        "OLHHLLMMDDMMMDO.",
        "OLLLMMDDMMMDDDO.",
        "OLLMMDDMMMDDDDO.",
        "OMMMDDMMMDDMDDO.",
        "OMMDDMMMDDMMDDO.",
        "OMMDMMMDDMMMDDDO",
        "OMDMMMDDMMMDDDDO",
        "OMMMMDDMMMDDDDO.",
        "OMMMDDMMMDDDDO..",
        "ODDDDMMMMDDDDO..",
        ".OOOOOOOOOOOO...",
        "................",
    ]
    # Keep cube perfectly square (15 wide cols 0..14, 15 tall rows 0..14)
    melon = [
        ".......Tt.......",
        ".......TO.......",
        ".OOOOOOOOOOOOOO.",
        "OLLLLMMMDDMMMDO.",
        "OLHHLLMMDDMMMDO.",
        "OLLLMMDDMMMDDDO.",
        "OLLMMDDMMMDDDDO.",
        "OMMMDDMMMDDMDDO.",
        "OMMDDMMMDDMMDDO.",
        "OMMDMMMDDMMMDDDO",
        "OMDMMMDDMMMDDDDO",
        "OMMMMDDMMMDDDDO.",
        "OMMMDDMMMDDDDO..",
        "ODDDDMMMMDDDDO..",
        ".OOOOOOOOOOOO...",
        "................",
    ]
    # Make right side completely crisp straight edge (cols 1..15 -> 15 wide exact square body)
    melon = [
        ".......Tt.......",
        ".......TO.......",
        ".OOOOOOOOOOOOOO.",
        "OLLLMMMDDMMMMDO.",
        "OLHHLLMMDDMMMDO.",
        "OLLLMMDDMMMDDDO.",
        "OLLMMDDMMMDDDDO.",
        "OMMMDDMMMDDMDDO.",
        "OMMDDMMMDDMMDDO.",
        "OMMDMMMDDMMMDDDO"[0:15] + "O",
        "OMDMMMDDMMMDDDO"[0:15] + "O",
        "OMMMMDDMMMDDDDO.",
        "OMMMDDMMMDDDDDO.",
        "ODDDDMMMMDDDDDO.",
        ".OOOOOOOOOOOOOO.",
        "................",
    ]
    melon[9]  = "OMMDMMMDDMMMDDDO"
    melon[10] = "OMDMMMDDMMMDDDDO"
    melon = [
        ".......Tt.......",
        ".......TO.......",
        ".OOOOOOOOOOOOOO.",
        ".OLLLLMMMDDMMDO.",
        ".OLHHLLMMDDMMDO.",
        ".OLLLMMDDMMMDDDO",
        ".OLLMMDDMMMDDDDO",
        ".OMMMDDMMMDDMDDO",
        ".OMMDDMMMDDMMDDO",
        ".OMMDMMMDDMMMDD.",
        ".OMDMMMDDMMMDDDO",
        ".OMMMMDDMMMDDDDO",
        ".OMMMDDMMMDDDDO.",
        ".ODDDDMMMMDDDDO.",
        "..OOOOOOOOOOOO..",
        "................",
    ]
    # Cleanest symmetric 15x15 cube (cols 1..15 = 15px wide, rows 0..14 = 15px tall):
    melon = [
        ".......Tt.......",
        ".......TO.......",
        ".OOOOOOOOOOOOOO.",
        ".OLLLLMMMDDMMDO.",
        ".OLHHLLMMDDMMDO.",
        ".OLLLMMDDMMMDDDO",
        ".OLLMMDDMMMDDDDO",
        ".OMMMDDMMMDDMDDO",
        ".OMMDDMMMDDMMDDO",
        ".OMMDMMMDDMMMDDO",
        ".OMDMMMDDMMMDDDO",
        ".OMMMMDDMMMDDDDO",
        ".OMMMDDMMMDDDDDO",
        ".ODDDDMMMMDDDDDO",
        ".OOOOOOOOOOOOOOO",
        "................",
    ]
    # Straighten left/right edges to exact 15 cols (1..15) so cube looks ultra-crisp!
    melon = [
        ".......Tt.......",
        ".......TO.......",
        ".OOOOOOOOOOOOOOO",
        ".OLLLLMMMDDMMMDO",
        ".OLHHLLMMDDMMMDO",
        ".OLLLMMDDMMMDDDO",
        ".OLLMMDDMMMDDDDO",
        ".OMMMDDMMMDDMDDO",
        ".OMMDDMMMDDMMDDO",
        ".OMMDMMMDDMMMDDO",
        ".OMDMMMDDMMMDDDO",
        ".OMMMMDDMMMDDDDO",
        ".OMMMDDMMMDDDDDO",
        ".ODDDDMMMMDDDDDO",
        ".OOOOOOOOOOOOOOO",
        "................",
    ]
    write_svg(t, "Watermelon.svg", grid_to_svg(melon, melon_pal, 16, 16, "BlockyCraft Watermelon", pixel_scale=14))

    # 5. Strawberry (12x14 @ 14x -> 168x196, smallest fruit)
    berry_pal = {
        "O": "#5E0F24",
        "S": "#A61B3B",
        "M": "#E3324F",
        "L": "#FF6675",
        "E": "#FFE5A3",  # clean seed dot
        "G": "#255E27",
        "g": "#52B53B",
        "l": "#96DF52",
    }
    berry = [
        "................",
        "......GGGG......",
        "....GGgllgGG....",
        "..GgllgGGgllgG..",
        "..GGggGGGGggGG..",
        "..OLLLMGGMMMOO..",
        "..OLLMMEMMMMSO..",
        "..OLMLMMMMEMSO..",
        "..OMMMEMMMMSSO..",
        "...OMMMMMMSSO...",
        "...OMEMMMMSSO...",
        "....OMMMSSSO....",
        ".....OSSSSO.....",
        "......OSSO......",
        ".......OO.......",
        "................",
    ]
    write_svg(t, "Strawberry.svg", grid_to_svg(berry, berry_pal, 16, 16, "BlockyCraft Strawberry", pixel_scale=14))

    # 6. GoldenStarfruit (16x15 @ 14x -> 224x210, bold chunky 5-point golden star)
    star_pal = {
        "O": "#6B4208",
        "S": "#C47E12",
        "M": "#F5B81D",
        "L": "#FFE052",
        "H": "#FFFBE0",
    }
    star = [
        ".......OO.......",
        "......OLLO......",
        "......OLMO......",
        ".....OLLMMO.....",
        ".OOOOLLHMMOOOOO.",
        "OLLLLLHMMMMMMMSO",
        ".OLLLMMMMMMMSSO.",
        "..OLMMMMMMMSSO..",
        "...OMMMMMMSSO...",
        "...OMMMMMMSSO...",
        "..OMMMSSSSSSSO..",
        "..OMMSSOOOSSSO..",
        ".OMMSSO...OSSO..",
        ".OMSOO.....OOSO.",
        "..OO.........OO.",
        "................",
    ]
    write_svg(t, "GoldenStarfruit.svg", grid_to_svg(star, star_pal, 16, 16, "BlockyCraft Golden Starfruit", pixel_scale=14))

    # 7. Bomb (13x15 @ 14x -> 182x210, IP-SAFE hazard-striped crate, NO TNT text!)
    bomb_pal = {
        "O": "#12141A",  # near-black outline (allowed for Bomb only)
        "S": "#232733",  # cool dark slate shadow
        "M": "#363D4D",  # charcoal midtone
        "L": "#505B73",  # top lit slate
        "R": "#E02B2B",  # crisp hazard red
        "Y": "#FFD426",  # crisp hazard yellow
        "F": "#6B4A2B",  # fuse dark
        "f": "#A67B4E",  # fuse lit
        "P": "#FF6A1A",  # spark orange
        "Q": "#FFFCE6",  # spark white-hot core
    }
    bomb = [
        "..........P.P...",
        ".........PYQYP..",
        "........FfPYP...",
        ".......FF.P.P...",
        "..OOOOOOOOOOOO..",
        ".OLLLMMMMMMMMSO.",
        ".OLMMMMMMMMMMSO.",
        ".ORRYRRYYRRYYRO.",
        ".ORYRRYYRRYYRRO.",
        ".OYRRYYRRYYRRSO.",
        ".ORRYYRRYYRRSSO.",
        ".OMMMMMMMMMSSSO.",
        ".OMMMMMMMSSSSSO.",
        ".OSSSSSSSSSSSSO.",
        "..OOOOOOOOOOOO..",
        "................",
    ]
    bomb = [
        "...........P.P..",
        "..........PYQYP.",
        "........Ff.PYP..",
        ".......FF..P.P..",
        "..OOOOOOOOOOO...",
        "..OLLLMMMMMMSO..",
        "..OLMMMMMMMMSO..",
        "..ORRYRRYYRRYO..",
        "..ORYRRYYRRYYO..",
        "..OYRRYYRRYYRO..",
        "..ORRYYRRYYRRO..",
        "..OMMMMMMMSSSO..",
        "..OMMMMMSSSSSO..",
        "..OSSSSSSSSSSO..",
        "..OOOOOOOOOOO...",
        "................",
    ]
    # Center cleanly (13 cols 2..14, 15 rows 0..14)
    write_svg(t, "Bomb.svg", grid_to_svg(bomb, bomb_pal, 16, 16, "BlockyCraft Bomb", pixel_scale=14))

    # 8. HeartPickup (13x12 @ 14x -> 182x168, matches ClayStudio/RibbonKawaii compact heart!)
    heart_pal = {
        "O": "#66102F",
        "S": "#B31D4E",
        "M": "#ED3468",
        "L": "#FF7094",
        "H": "#FFD9E6",
    }
    heart = [
        "................",
        "................",
        "..OOOO...OOOO...",
        ".OLLLLO.OMMMMO..",
        ".OLHLLLOOMMMMSO.",
        ".OLHLLLMMMMMMSO.",
        ".OLLMMMMMMMMMSO.",
        "..OMMMMMMMMMSSO.",
        "...OMMMMMMMSSO..",
        "....OMMMMMSSO...",
        ".....OMMMSSO....",
        "......OMSSO.....",
        ".......OO.......",
        "................",
        "................",
        "................",
    ]
    # Exact symmetric 13-col heart (cols 1..13, rows 2..13 -> 13x12!)
    heart = [
        "................",
        "................",
        "..OOO...OOO.....",
        ".OLLLO.OMMMO....",
        "OLHLLLOOMMMMSO..",
        "OLHLLLMMMMMMSO..",
        "OLLMMMMMMMMMSO..",
        ".OMMMMMMMMMSSO..",
        "..OMMMMMMMSSO...",
        "...OMMMMMSSO....",
        "....OMMMSSO.....",
        ".....OMSSO......",
        "......OO........",
        "................",
        "................",
        "................",
    ]
    # Shift right by 1 col for perfect 1..13 centering (cols 0..12 +1 -> 1..13)
    heart = [
        "................",
        "................",
        "...OOO...OOO....",
        "..OLLLO.OMMMO...",
        ".OLHLLLOOMMMMSO.",
        ".OLHLLLMMMMMMSO.",
        ".OLLMMMMMMMMMSO.",
        "..OMMMMMMMMMSSO.",
        "...OMMMMMMMSSO..",
        "....OMMMMMSSO...",
        ".....OMMMSSO....",
        "......OMSSO.....",
        ".......OO.......",
        "................",
        "................",
        "................",
    ]
    # Fix right side symmetry of row 4-6 (cols 1..13 = 13 chars: indices 1..13)
    heart = [
        "................",
        "................",
        "...OOO...OOO....",
        "..OLLLO.OMMMO...",
        ".OLHLLLOOMMMSO..",
        ".OLHLLLMMMMMMSO.",
        ".OLLMMMMMMMMMSO.",
        ".OMMMMMMMMMMSSO.",
        "..OMMMMMMMMSSO..",
        "...OMMMMMMSSO...",
        "....OMMMMSSO....",
        ".....OMMSSO.....",
        "......OSSO......",
        ".......OO.......",
        "................",
        "................",
    ]
    # Double check exact bbox: cols 1..14 (14 wide) or 2..14 (13 wide) -> let's make it strictly 13x12!
    heart = [
        "................",
        "................",
        "...OOO...OOO....",
        "..OLLLO.OMMMO...",
        ".OLHLLLOOMMMSO..",
        ".OLHLLLMMMMMMSO.",
        ".OLLMMMMMMMMSSO.",
        "..OMMMMMMMMSSO..",
        "...OMMMMMMSSO...",
        "....OMMMMSSO....",
        ".....OMMSSO.....",
        "......OSSO......",
        ".......OO.......",
        "................",
        "................",
        "................",
    ]
    heart[4]  = ".OLHLLLOMMMMMSO."
    heart[5]  = ".OLLMMMMMMMMSSO."
    heart[6]  = ".OMMMMMMMMMMSSO."
    heart[7]  = "..OMMMMMMMMSSO.."
    heart[8]  = "...OMMMMMMSSO..."
    heart[9]  = "....OMMMMSSO...."
    heart[10] = ".....OMMSSO....."
    heart[11] = "......OSSO......"
    heart[12] = ".......OO......."
    heart[4]  = ".OLHLLLOMMMMSO.."
    heart[4]  = "..OLLLO.OMMMO..."
    # Cleanest mathematically symmetric 13x11 + tip = 13x12 (cols 1..13, center col = 7):
    heart = [
        "................",
        "................",
        "...OOO...OOO....",
        "..OLLLO.OMMMO...",
        ".OLHLLLOMMMMMSO.",
        ".OLLMMMMMMMMMSO.",
        ".OMMMMMMMMMMSSO.",
        "..OMMMMMMMMSSO..",
        "...OMMMMMMSSO...",
        "....OMMMMSSO....",
        ".....OMMSSO.....",
        "......OSSO......",
        ".......OO.......",
        "................",
        "................",
        "................",
    ]
    # Wait row 4 has col 1..14 (14 wide). To be strictly 13 wide symmetric about col 7 (1..13):
    heart = [
        "................",
        "................",
        "...OOO...OOO....",
        "..OLLLO.OMMMO...",
        ".OLHLLLOOMMMSO..",
        ".OLLMMMMMMMMMO..",
        ".OMMMMMMMMMMSO..",
        "..OMMMMMMMMSO...",
        "...OMMMMMMSO..",
        "....OMMMMSO.....",
        ".....OMMSO......",
        "......OSO.......",
        ".......O........",
        "................",
        "................",
        "................",
    ]
    heart[8] = "...OMMMMMMSO...."
    # Wait rows 4-6 col 1..13: let's write each line exact len 16, center between col 7 & 8!
    heart = [
        "................",
        "................",
        "...OOO...OOO....",
        "..OLLLO.OMMMO...",
        ".OLHLLLOMMMMMSO.",
        ".OLLMMMMMMMMMSO.",
        ".OMMMMMMMMMMSSO.",
        "..OMMMMMMMMSSO..",
        "...OMMMMMMSSO...",
        "....OMMMMSSO....",
        ".....OMMSSO.....",
        "......OSSO......",
        ".......OO.......",
        "................",
        "................",
        "................",
    ]
    # Notice: rows 2..13 = 12 rows tall! Cols 1..14 = 14 cols wide? Wait let's make row 4-6 col 2..14:
    # row 2: ...OOO...OOO.... -> O at 3..5, 9..11 (width 9, center=7.0!)
    # row 3: ..OLLLO.OMMMO... -> O at 2, 12 (width 11, center=7.0!)
    # row 4: .OLHLLLOMMMMMSO. -> O at 1, 14 (width 14, center=7.5 -> off by 0.5!)
    # So to stay centered at 7.0 with width 13: O at 1 and 13!
    heart = [
        "................",
        "................",
        "...OO.....OO....",
        "..OLLO...OMMO...",
        ".OLHLLO.OMMMSO..",
        ".OLHLLLOMMMMMSO.",
        ".OLLMMMMMMMMMSO.",
        ".OMMMMMMMMMMSSO.",
        "..OMMMMMMMMSSO..",
        "...OMMMMMMSSO...",
        "....OMMMMSSO....",
        ".....OMMSSO.....",
        "......OSSO......",
        ".......OO.......",
        "................",
        "................",
    ]
    heart = [
        "................",
        "................",
        "...OOO...OOO....",  # 3..5, 9..11 (sym around 7)
        "..OLLLO.OMMMO...",  # 2..6, 8..12 (sym around 7)
        ".OLHLLLOOMMMMO..",  # 1..13 (13 wide exact, sym around 7!)
        ".OLLMMMMMMMMMO..",  # 1..13 (13 wide exact)
        ".OMMMMMMMMMSSO..",  # 1..13 (13 wide exact)
        "..OMMMMMMMSSO...",  # 2..12 (11 wide)
        "...OMMMMMSSO....",  # 3..11 (9 wide)
        "....OMMMSSO.....",  # 4..10 (7 wide)
        ".....OMSSO......",  # 5..9  (5 wide)
        "......OSO.......",  # 6..8  (3 wide)
        ".......O........",  # 7     (1 wide -> 11 rows tall, 13x11 -> wait add 1 body row = 13x12!)
        "................",
        "................",
        "................",
    ]
    heart = [
        "................",
        "................",
        "...OOO...OOO....",  # row 2: 3..5, 9..11
        "..OLLLO.OMMMO...",  # row 3: 2..6, 8..12
        ".OLHLLLOOMMMMO..",  # row 4: 1..13 (13 wide)
        ".OLHLLLMMMMMMO..",  # row 5: 1..13 (13 wide)
        ".OLLMMMMMMMMMO..",  # row 6: 1..13 (13 wide)
        ".OMMMMMMMMMSSO..",  # row 7: 1..13 (13 wide)
        "..OMMMMMMMSSO...",  # row 8: 2..12
        "...OMMMMMSSO....",  # row 9: 3..11
        "....OMMMSSO.....",  # row 10: 4..10
        ".....OMSSO......",  # row 11: 5..9
        "......OSO.......",  # row 12: 6..8
        ".......O........",  # row 13: 7 -> EXACT 13x12! (182x168 px)
        "................",
        "................",
    ]
    write_svg(t, "HeartPickup.svg", grid_to_svg(heart, heart_pal, 16, 16, "BlockyCraft Heart", pixel_scale=14))

    # 9. Basket_BlockyCraft (48x26, straight-on flat wooden slat crate, rivets, TRUE alpha=0 gaps!)
    basket_pal = {
        "O": "#331E10",  # dark warm walnut outline
        "S": "#6B3F1E",  # shaded oak
        "M": "#9E6330",  # warm oak midtone
        "L": "#C98A4B",  # sunlit oak plank
        "H": "#E3B374",  # top rim highlight
        "R": "#2C3340",  # iron rivet shadow
        "r": "#7C8A9E",  # iron rivet mid
        "h": "#B8C5D6",  # iron rivet glint
    }
    basket_front = [
        "OOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOO",
        "OHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHO",
        "OLLRRRRLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLRRRRLSO",
        "OLLRhhrLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLRhhrLSO",
        "OSSRrrSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSRrrSSO",
        "OOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOO",
        ".OLMS......................................SMSO.",
        ".OLMS......................................SMSO.",
        ".OLMS......................................SMSO.",
        ".OMMOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOSSO.",
        ".OMMLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLSSO.",
        ".OMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMSSO.",
        ".OSSOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOSSO.",
        "..OLMS....................................SMSO..",
        "..OLMS....................................SMSO..",
        "..OMMOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOSSO..",
        "..OMMLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLSSO..",
        "..OMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMSSO..",
        "..OSSOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOSSO..",
        "...OLMS..................................SMSO...",
        "...OLMS..................................SMSO...",
        "...OMMOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOSSO...",
        "...OMMLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLSSO...",
        "...OMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMSSO...",
        "...OSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSO...",
        "....OOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOO....",
    ]
    write_svg(t, "Basket_BlockyCraft.svg", grid_to_svg(basket_front, basket_pal, 48, 26, "BlockyCraft Basket Front"))

    # 10. BasketBack_BlockyCraft (48x26, exact matching outer silhouette, darker cooler wood, TRUE alpha=0 gaps!)
    back_pal = {
        "O": "#24150B",
        "S": "#3E2312",
        "M": "#5C361C",
        "L": "#784928",
    }
    basket_back = [
        "OOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOO",
        "OLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLO",
        "OMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMO",
        "OMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMO",
        "OSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSO",
        "OOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOO",
        ".OMMS........OMMO......OMMO......OMMO......SMMO.",
        ".OMMS........OMMO......OMMO......OMMO......SMMO.",
        ".OMMS........OMMO......OMMO......OMMO......SMMO.",
        ".OMMS........OMMO......OMMO......OMMO......SMMO.",
        ".OMMS........OMMO......OMMO......OMMO......SMMO.",
        ".OMMS........OMMO......OMMO......OMMO......SMMO.",
        ".OSSO........OMMO......OMMO......OMMO......OSSO.",
        "..OMMS.......OMMO......OMMO......OMMO.....SMMO..",
        "..OMMS.......OMMO......OMMO......OMMO.....SMMO..",
        "..OMMS.......OMMO......OMMO......OMMO.....SMMO..",
        "..OMMS.......OMMO......OMMO......OMMO.....SMMO..",
        "..OMMS.......OMMO......OMMO......OMMO.....SMMO..",
        "..OSSO.......OMMO......OMMO......OMMO.....OSSO..",
        "...OMMS......OMMO......OMMO......OMMO....SMMO...",
        "...OMMS......OMMO......OMMO......OMMO....SMMO...",
        "...OMMS......OMMO......OMMO......OMMO....SMMO...",
        "...OMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMO...",
        "...OMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMO...",
        "...OSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSO...",
        "....OOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOO....",
    ]
    write_svg(t, "BasketBack_BlockyCraft.svg", grid_to_svg(basket_back, back_pal, 48, 26, "BlockyCraft Basket Back"))

    # 11. Bg_BlockyCraft.svg (1080x1920 — smooth clean sky, cream-yellow blocky sun, layered clouds, bottom 18% hills + grass/soil)
    # 18% bottom starts at y = 1574 (1920 * 0.82 = 1574.4)
    bg = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1080 1920" width="1080" height="1920">
  <title>BlockyCraft Background</title>
  <defs>
    <linearGradient id="skyGrad" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0%" stop-color="#58A9E6"/>
      <stop offset="52%" stop-color="#89CDF5"/>
      <stop offset="82%" stop-color="#C5EAFD"/>
      <stop offset="100%" stop-color="#D9F3FF"/>
    </linearGradient>
    <linearGradient id="sunGlow" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0%" stop-color="#FFFBE0" stop-opacity="0.22"/>
      <stop offset="100%" stop-color="#FFF6C4" stop-opacity="0.06"/>
    </linearGradient>
  </defs>

  <!-- Clean, silky-smooth daytime sky (NO noise, NO checkerboard) -->
  <rect x="0" y="0" width="1080" height="1920" fill="url(#skyGrad)"/>

  <!-- Soft blocky cream-yellow sun (upper right) -->
  <g shape-rendering="crispEdges">
    <rect x="768" y="216" width="192" height="192" fill="url(#sunGlow)"/>
    <rect x="792" y="240" width="144" height="144" fill="#FFEFA8"/>
    <rect x="816" y="264" width="96" height="96" fill="#FFF9D6"/>
    <rect x="816" y="240" width="48" height="24" fill="#FFF6C4"/>
  </g>

  <!-- Layered soft blocky clouds (3 calm clusters) -->
  <g shape-rendering="crispEdges">
    <!-- Cloud 1: upper left (non-overlapping clean stepped layers) -->
    <rect x="84" y="444" width="276" height="24" fill="#E3F2FC"/>
    <rect x="108" y="408" width="228" height="36" fill="#FFFFFF"/>
    <rect x="156" y="372" width="108" height="36" fill="#FFFFFF"/>

    <!-- Cloud 2: mid right -->
    <rect x="696" y="732" width="300" height="24" fill="#E3F2FC"/>
    <rect x="732" y="696" width="228" height="36" fill="#FFFFFF"/>
    <rect x="780" y="660" width="120" height="36" fill="#FFFFFF"/>

    <!-- Cloud 3: lower left soft horizon cloud -->
    <rect x="132" y="1098" width="252" height="24" fill="#E8F6FE" opacity="0.82"/>
    <rect x="168" y="1062" width="168" height="36" fill="#FFFFFF" opacity="0.84"/>
    <rect x="216" y="1032" width="84" height="30" fill="#FFFFFF" opacity="0.84"/>
  </g>

  <!-- Bottom 18% (y >= 1574): Distant blue-green hills + low-contrast blocky meadow & earth -->
  <g shape-rendering="crispEdges">
    <!-- Far soft hills -->
    <path d="M0,1692 L96,1692 L96,1656 L192,1656 L192,1620 L312,1620 L312,1656 L408,1656 L408,1680 L552,1680 L552,1632 L648,1632 L648,1596 L816,1596 L816,1632 L912,1632 L912,1668 L1080,1668 L1080,1920 L0,1920 Z" fill="#81BCA7"/>
    <path d="M0,1692 L96,1692 L96,1656 L192,1656 L192,1620 L312,1620 L312,1656 L408,1656 L408,1680 L552,1680 L552,1632 L648,1632 L648,1596 L816,1596 L816,1632 L912,1632 L912,1668 L1080,1668 L1080,1680 L912,1680 L912,1644 L816,1644 L816,1608 L648,1608 L648,1644 L552,1644 L552,1692 L408,1692 L408,1668 L312,1668 L312,1632 L192,1632 L192,1668 L96,1668 L96,1704 L0,1704 Z" fill="#92C9B5"/>

    <!-- Mid meadow hills -->
    <path d="M0,1716 L120,1716 L120,1692 L240,1692 L240,1716 L384,1716 L384,1740 L696,1740 L696,1716 L840,1716 L840,1680 L984,1680 L984,1704 L1080,1704 L1080,1920 L0,1920 Z" fill="#6FA662"/>
    <path d="M0,1716 L120,1716 L120,1692 L240,1692 L240,1716 L384,1716 L384,1740 L696,1740 L696,1716 L840,1716 L840,1680 L984,1680 L984,1704 L1080,1704 L1080,1716 L984,1716 L984,1692 L840,1692 L840,1728 L696,1728 L696,1752 L384,1752 L384,1728 L240,1728 L240,1704 L120,1704 L120,1728 L0,1728 Z" fill="#82BA73"/>

    <!-- Foreground clean blocky earth band (low-contrast calm strata, NO noisy speckle) -->
    <rect x="0" y="1800" width="1080" height="120" fill="#78563C"/>
    <rect x="0" y="1848" width="1080" height="72" fill="#694A33"/>
    <rect x="0" y="1896" width="1080" height="24" fill="#5A3E2B"/>

    <!-- Subtle wide terrain shading blocks -->
    <rect x="144" y="1848" width="144" height="24" fill="#5F422E"/>
    <rect x="576" y="1848" width="192" height="24" fill="#5F422E"/>
    <rect x="888" y="1824" width="120" height="24" fill="#704F36"/>

    <!-- Foreground blocky grass cap with clean stepped overhang -->
    <rect x="0" y="1776" width="1080" height="24" fill="#68A84F"/>
    <rect x="0" y="1776" width="1080" height="12" fill="#7EBD62"/>
    <rect x="0" y="1800" width="120" height="12" fill="#568F40"/>
    <rect x="192" y="1800" width="168" height="12" fill="#568F40"/>
    <rect x="456" y="1800" width="144" height="12" fill="#568F40"/>
    <rect x="696" y="1800" width="168" height="12" fill="#568F40"/>
    <rect x="936" y="1800" width="144" height="12" fill="#568F40"/>
    <rect x="72" y="1812" width="24" height="12" fill="#568F40"/>
    <rect x="288" y="1812" width="24" height="12" fill="#568F40"/>
    <rect x="528" y="1812" width="24" height="12" fill="#568F40"/>
    <rect x="792" y="1812" width="24" height="12" fill="#568F40"/>
    <rect x="984" y="1812" width="24" height="12" fill="#568F40"/>
  </g>
</svg>
"""
    write_svg(t, "Bg_BlockyCraft.svg", bg)


# =============================================================================
# PACK B: PIXEL ARCADE (Crisp 16-bit arcade, vibrant red apple, TRUE round bomb)
# =============================================================================

def build_pixel_arcade() -> None:
    t = "PixelArcade"

    # 1. Apple (balanced round vivid arcade red, shaded green leaf)
    apple_pal = {
        "O": "#590C1C",  # deep ruby-plum outline
        "S": "#A81228",  # cool crimson shadow
        "M": "#E81E2B",  # vivid arcade red
        "L": "#FF5247",  # bright warm scarlet highlight
        "H": "#FFD9C7",  # crisp specular glint
        "T": "#522E17",  # dark stem
        "t": "#8A542B",  # lit stem
        "G": "#1A4D24",  # dark green leaf outline/shadow
        "g": "#3CC442",  # vivid leaf midtone
        "l": "#94F054",  # bright leaf highlight
    }
    apple = [
        "................",
        ".........GGG....",
        ".......TGlggG...",
        ".......tGggG....",
        "....OOOtOOOOO...",
        "..OOLLLMMMMMSO..",
        ".OLHHLLMMMMMMSO.",
        ".OLHLLMMMMMMMSO.",
        ".OLLMMMMMMMMSSO.",
        ".OMMMMMMMMMMSSO.",
        ".OMMMMMMMMMSSO..",
        "..OMMMMMMMSSSO..",
        "...OMMMMMSSSO...",
        "....OSSOOSSO....",
        ".....OO..OO.....",
        "................",
    ]
    write_svg(t, "Apple.svg", grid_to_svg(apple, apple_pal, 16, 16, "PixelArcade Apple", pixel_scale=14))

    # 2. Banana (13x14 @ 14x -> 182x196, crisp curved 16-bit arcade yellow)
    banana_pal = {
        "O": "#5E3C0A",
        "S": "#C27E12",
        "M": "#FFCC1A",
        "L": "#FFF066",
        "H": "#FFFFD9",
        "T": "#472B0F",
    }
    banana = [
        "................",
        "...........TT...",
        "..........TOOT..",
        "..........OMSO..",
        ".........OLMSO..",
        ".........OLMSO..",
        "........OLHMSO..",
        "........OLMMSO..",
        ".......OLMMSSO..",
        "......OLMMMSSO..",
        "....OLLMMMSSO...",
        "...OLMMMSSOO....",
        "..OTMMSSOO......",
        ".TTOOOOO........",
        "................",
        "................",
    ]
    write_svg(t, "Banana.svg", grid_to_svg(banana, banana_pal, 16, 16, "PixelArcade Banana", pixel_scale=14))

    # 3. Orange (13x14 @ 14x -> 182x196, round juicy arcade tangerine)
    orange_pal = {
        "O": "#692408",
        "S": "#C9450E",
        "M": "#FF7B14",
        "L": "#FFAE33",
        "H": "#FFEBA3",
        "T": "#522E17",
        "G": "#1A4D24",
        "g": "#3CC442",
        "l": "#94F054",
    }
    orange = [
        "................",
        ".........GGG....",
        ".......TGlggG...",
        ".......TGgGG....",
        ".....OOOOOOO....",
        "...OOLLLMMMMOO..",
        "..OLHHLLMMMMMSO.",
        "..OLHLLMMMMMMSO.",
        "..OLLMMMMMMMMSO.",
        "..OMMMMMMMMMMSO.",
        "..OMMMMMMMMMSSO.",
        "...OMMMMMMMSSO..",
        "...OSSSSSSSSO...",
        "....OOOOOOOO....",
        "................",
        "................",
    ]
    # Note: 13 wide exact (cols 2..14), 14 tall (rows 1..14)
    write_svg(t, "Orange.svg", grid_to_svg(orange, orange_pal, 16, 16, "PixelArcade Orange", pixel_scale=14))

    # 4. Watermelon (15x15 @ 14x -> 210x210, plump round 16-bit striped whole melon — LARGEST fruit!)
    melon_pal = {
        "O": "#113B1C",  # deep forest outline
        "D": "#1E6B2E",  # dark emerald stripe
        "M": "#3EB846",  # bright emerald midtone
        "L": "#85E866",  # sunlit green arc
        "H": "#D4FFBA",  # crisp specular glint
        "T": "#522E17",  # dark stem
        "t": "#8A542B",  # lit stem
    }
    melon = [
        ".......Tt.......",
        ".......TO.......",
        "....OOOOOOOOO...",
        "..OODLLMDDMLDO..",
        ".ODHLLMMDDMMLDO.",
        ".OLLLMMDDMMMDDDO",
        "OMMLMMDDMMMDDDDO",
        "OMMMDDMMMDDMMDDO",
        "OMMDDMMMDDMMMDDO",
        "OMMDMMMDDMMMDDDO",
        "OMDMMMDDMMMDDDDO",
        ".OMMMDDMMMDDDDO.",
        ".OMMDDMMMDDDDDO.",
        "..OODDDDMMMMDO..",
        "....OOOOOOOOO...",
        "................",
    ]
    # Make exact 15 wide (cols 1..15) symmetrical round melon!
    melon = [
        ".......Tt.......",
        ".......TO.......",
        ".....OOOOOOO....",
        "...OODLLMMMLDO..",
        "..ODHLLMMDDMLDO.",
        ".ODLLMMDDMMMDDDO",
        ".OMMMDDMMMDDMDDO",
        ".OMMDDMMMDDMMDDO",
        ".OMMDMMMDDMMMDDO",
        ".OMDMMMDDMMMDDDO",
        ".OMMMMDDMMMDDDDO",
        ".OMMMDDMMMDDDDDO",
        "..OMDDMMMDDDDDO.",
        "...ODDDDMMMMDO..",
        ".....OOOOOOO....",
        "................",
    ]
    write_svg(t, "Watermelon.svg", grid_to_svg(melon, melon_pal, 16, 16, "PixelArcade Watermelon", pixel_scale=14))

    # 5. Strawberry (12x14 @ 14x -> 168x196, smallest fruit)
    berry_pal = {
        "O": "#590B24",
        "S": "#B0143E",
        "M": "#F22449",
        "L": "#FF667A",
        "H": "#FFD4DE",
        "E": "#FFE885",
        "G": "#195426",
        "g": "#42C94B",
        "l": "#9BF266",
    }
    berry = [
        "................",
        ".......GG.......",
        "....GGgllgGG....",
        "..GgllgGGgllgG..",
        "..GGggGGGGggGG..",
        "..OLHLLGGMMMOO..",
        "..OLLMMEMMMMSO..",
        "..OLMLMMMMEMSO..",
        "..OMMMEMMMMSSO..",
        "...OMMMMMMSSO...",
        "...OMEMMMMSSO...",
        "....OMMMSSSO....",
        ".....OSSSSO.....",
        "......OSSO......",
        ".......OO.......",
        "................",
    ]
    write_svg(t, "Strawberry.svg", grid_to_svg(berry, berry_pal, 16, 16, "PixelArcade Strawberry", pixel_scale=14))

    # 6. GoldenStarfruit (16x15 @ 14x -> 224x210, crisp shiny 5-point arcade star)
    star_pal = {
        "O": "#663B06",
        "S": "#CC7E0E",
        "M": "#FFC414",
        "L": "#FFEB5C",
        "H": "#FFFFFF",
    }
    star = [
        ".......OO.......",
        "......OLLO......",
        "......OLMO......",
        ".....OLLMMO.....",
        "OOOOOLLHMMOOOOOO",
        "OLLLLLHMMMMMMMSO",
        ".OLLLMMMMMMMSSO.",
        "..OLMMMMMMMSSO..",
        "...OMMMMMMSSO...",
        "...OMMMMMMSSO...",
        "..OMMMSSSSSSSO..",
        "..OMMSSOOOSSSO..",
        ".OMMSSO...OSSO..",
        ".OMSOO.....OOSO.",
        "..OO.........OO.",
        "................",
    ]
    write_svg(t, "GoldenStarfruit.svg", grid_to_svg(star, star_pal, 16, 16, "PixelArcade Golden Starfruit", pixel_scale=14))

    # 7. Bomb (13x15 @ 14x -> 182x210, TRUE 1:1 circular round bomb!)
    bomb_pal = {
        "O": "#0E0F1A",  # near-black outline (allowed for Bomb)
        "S": "#22263D",  # cool deep indigo steel shadow
        "M": "#384163",  # steel blue midtone
        "L": "#6978A8",  # glossy steel arc
        "H": "#B8C7F0",  # specular dot
        "R": "#F02434",  # crisp hazard red
        "Y": "#FFE026",  # crisp hazard yellow
        "F": "#694524",  # fuse dark
        "f": "#AD7D49",  # fuse lit
        "P": "#FF6B1A",  # spark orange
        "Q": "#FFE433",  # spark yellow
        "W": "#FFFFFF",  # spark white-hot center
    }
    bomb = [
        "...........P.P..",
        "..........PQWQP.",
        "........fF.PQP..",
        "......OOOOO.P...",
        "....OOLLLLLOO...",
        "...OLHHLLMMMMO..",
        "..OLHLLMMMMMMMO.",
        "..OLLMMMMMMMMMO.",
        "..ORRYYRRYYRRYO.",
        "..OYRRYYRRYYRRO.",
        "..OMMMMMMMMMMSO.",
        "..OMMMMMMMMMSSO.",
        "...OMMMMMMMSSO..",
        "....OSSSSSSSO...",
        "......OOOOO.....",
        "................",
    ]
    write_svg(t, "Bomb.svg", grid_to_svg(bomb, bomb_pal, 16, 16, "PixelArcade Bomb", pixel_scale=14))

    # 8. HeartPickup (13x12 @ 14x -> 182x168, matches ClayStudio/RibbonKawaii compact heart!)
    heart_pal = {
        "O": "#590A2B",
        "S": "#B3144B",
        "M": "#FF2462",
        "L": "#FF709B",
        "H": "#FFE0EC",
    }
    heart = [
        "................",
        "................",
        "...OOO...OOO....",
        "..OLLLO.OMMMO...",
        ".OLHLLLOOMMMMO..",
        ".OLHLLLMMMMMMO..",
        ".OLLMMMMMMMMMO..",
        ".OMMMMMMMMMSSO..",
        "..OMMMMMMMSSO...",
        "...OMMMMMSSO....",
        "....OMMMSSO.....",
        ".....OMSSO......",
        "......OSO.......",
        ".......O........",
        "................",
        "................",
    ]
    write_svg(t, "HeartPickup.svg", grid_to_svg(heart, heart_pal, 16, 16, "PixelArcade Heart", pixel_scale=14))

    # 9. Basket_PixelArcade (48x26, flat 2D dark arcade wire metal basket, TRUE alpha=0 mesh holes!)
    basket_pal = {
        "O": "#0E0F1F",  # deep indigo-black outline
        "S": "#232645",  # cool steel shadow
        "M": "#3C4373",  # steel indigo midtone
        "L": "#6976B5",  # raised rim bevel highlight
        "H": "#A6B5F2",  # specular top rim edge
        "Y": "#FFE026",  # arcade yellow trim accent
        "R": "#FF3855",  # arcade red trim accent
    }
    basket_front = [
        "OOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOO",
        "OHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHHO",
        "OLYYRRLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLRRYYLO",
        "OLYYRRMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMRRYYLO",
        "OSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSO",
        "OOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOO",
        ".OLMS..OM..OM..OM..OM..OM..OM..OM..OM..OM..SMSO.",
        ".OLMS..OM..OM..OM..OM..OM..OM..OM..OM..OM..SMSO.",
        ".OLMS..OM..OM..OM..OM..OM..OM..OM..OM..OM..SMSO.",
        ".OLMS..OM..OM..OM..OM..OM..OM..OM..OM..OM..SMSO.",
        ".OLLOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOSSO.",
        ".OLMLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLSSO.",
        ".OSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSO.",
        "..OLMS.OM..OM..OM..OM..OM..OM..OM..OM..OM.SMSO..",
        "..OLMS.OM..OM..OM..OM..OM..OM..OM..OM..OM.SMSO..",
        "..OLMS.OM..OM..OM..OM..OM..OM..OM..OM..OM.SMSO..",
        "..OLLOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOSSO..",
        "..OLMLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLSSO..",
        "..OSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSO..",
        "...OLM.OM..OM..OM..OM..OM..OM..OM..OM..OM.MSO...",
        "...OLM.OM..OM..OM..OM..OM..OM..OM..OM..OM.MSO...",
        "...OLM.OM..OM..OM..OM..OM..OM..OM..OM..OM.MSO...",
        "...OLLOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOSSO...",
        "...OMMLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLSSO...",
        "...OSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSO...",
        "....OOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOO....",
    ]
    write_svg(t, "Basket_PixelArcade.svg", grid_to_svg(basket_front, basket_pal, 48, 26, "PixelArcade Basket Front"))

    # 10. BasketBack_PixelArcade (48x26, exact matching silhouette, darker/recessed steel, TRUE alpha=0 mesh holes!)
    back_pal = {
        "O": "#090A14",
        "S": "#16182E",
        "M": "#25294A",
        "L": "#363C66",
    }
    basket_back = [
        "OOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOO",
        "OLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLLO",
        "OMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMO",
        "OMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMO",
        "OSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSO",
        "OOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOO",
        ".OMMS..OS..OS..OS..OS..OS..OS..OS..OS..OS..SMMO.",
        ".OMMS..OS..OS..OS..OS..OS..OS..OS..OS..OS..SMMO.",
        ".OMMS..OS..OS..OS..OS..OS..OS..OS..OS..OS..SMMO.",
        ".OMMS..OS..OS..OS..OS..OS..OS..OS..OS..OS..SMMO.",
        ".OMMMSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSMMO.",
        ".OMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMO.",
        ".OSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSO.",
        "..OMMS.OS..OS..OS..OS..OS..OS..OS..OS..OS.SMMO..",
        "..OMMS.OS..OS..OS..OS..OS..OS..OS..OS..OS.SMMO..",
        "..OMMS.OS..OS..OS..OS..OS..OS..OS..OS..OS.SMMO..",
        "..OMMMSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSMMO..",
        "..OMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMO..",
        "..OSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSO..",
        "...OMM.OS..OS..OS..OS..OS..OS..OS..OS..OS.MMO...",
        "...OMM.OS..OS..OS..OS..OS..OS..OS..OS..OS.MMO...",
        "...OMM.OS..OS..OS..OS..OS..OS..OS..OS..OS.MMO...",
        "...OMMSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSMMO...",
        "...OMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMO...",
        "...OSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSO...",
        "....OOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOO....",
    ]
    write_svg(t, "BasketBack_PixelArcade.svg", grid_to_svg(basket_back, back_pal, 48, 26, "PixelArcade Basket Back"))

    # 11. Bg_PixelArcade.svg (1080x1920 — smooth deep indigo night sky, zero dither, sparse stars, crescent moon, bottom 20% 2-layer retro skyline)
    # 20% bottom starts at y = 1536 (1920 * 0.80 = 1536)
    bg = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1080 1920" width="1080" height="1920">
  <title>PixelArcade Background</title>
  <defs>
    <linearGradient id="nightSky" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0%" stop-color="#0B0D24"/>
      <stop offset="45%" stop-color="#15183F"/>
      <stop offset="76%" stop-color="#25275E"/>
      <stop offset="92%" stop-color="#353473"/>
      <stop offset="100%" stop-color="#3D3878"/>
    </linearGradient>
    <mask id="crescentMask">
      <rect x="0" y="0" width="1080" height="1920" fill="#000"/>
      <circle cx="852" cy="276" r="54" fill="#FFF"/>
      <circle cx="876" cy="260" r="46" fill="#000"/>
    </mask>
  </defs>

  <!-- Smooth deep indigo night sky (NO Bayer dithering, NO checkerboard!) -->
  <rect x="0" y="0" width="1080" height="1920" fill="url(#nightSky)"/>

  <!-- Slender crescent moon (upper right) -->
  <rect x="780" y="204" width="144" height="144" fill="#FFF3BD" mask="url(#crescentMask)" shape-rendering="geometricPrecision"/>

  <!-- Sparse, quiet pixel stars -->
  <g shape-rendering="crispEdges">
    <!-- Tiny + twinkle stars -->
    <rect x="192" y="240" width="6" height="18" fill="#E3EAFF" opacity="0.80"/>
    <rect x="186" y="246" width="18" height="6" fill="#E3EAFF" opacity="0.80"/>

    <rect x="576" y="468" width="6" height="18" fill="#FFF2B8" opacity="0.72"/>
    <rect x="570" y="474" width="18" height="6" fill="#FFF2B8" opacity="0.72"/>

    <rect x="864" y="756" width="6" height="18" fill="#D4DFFF" opacity="0.65"/>
    <rect x="858" y="762" width="18" height="6" fill="#D4DFFF" opacity="0.65"/>

    <!-- Sparse tiny single-pixel stars -->
    <rect x="96" y="132" width="6" height="6" fill="#CED8FA" opacity="0.65"/>
    <rect x="372" y="156" width="6" height="6" fill="#FFF3C2" opacity="0.58"/>
    <rect x="648" y="192" width="6" height="6" fill="#CED8FA" opacity="0.50"/>
    <rect x="972" y="180" width="6" height="6" fill="#D4DFFF" opacity="0.55"/>
    <rect x="132" y="540" width="6" height="6" fill="#B9C5F0" opacity="0.55"/>
    <rect x="408" y="612" width="6" height="6" fill="#FFF3C2" opacity="0.50"/>
    <rect x="960" y="504" width="6" height="6" fill="#CED8FA" opacity="0.52"/>
    <rect x="264" y="840" width="6" height="6" fill="#B9C5F0" opacity="0.45"/>
    <rect x="684" y="924" width="6" height="6" fill="#CED8FA" opacity="0.42"/>
    <rect x="144" y="1092" width="6" height="6" fill="#B9C5F0" opacity="0.38"/>
    <rect x="516" y="1140" width="6" height="6" fill="#FFF3C2" opacity="0.35"/>
    <rect x="936" y="1116" width="6" height="6" fill="#B9C5F0" opacity="0.40"/>
  </g>

  <!-- Bottom 20% (y >= 1536): 2-layer retro city skyline with slanted roofs & antennas -->
  <g shape-rendering="crispEdges">
    <!-- Far Layer: muted dark violet-indigo towers -->
    <g fill="#212252">
      <!-- Left spire tower -->
      <rect x="48" y="1608" width="96" height="312"/>
      <polygon points="48,1608 144,1572 144,1608"/>
      <rect x="120" y="1542" width="6" height="36"/>

      <!-- Mid-left stepped tower -->
      <rect x="180" y="1644" width="120" height="276"/>
      <rect x="210" y="1620" width="60" height="24"/>

      <!-- Center-left tall slanted roof -->
      <rect x="336" y="1572" width="108" height="348"/>
      <polygon points="336,1572 336,1548 444,1572"/>
      <rect x="348" y="1536" width="6" height="18"/>

      <!-- Center low wide hall -->
      <rect x="468" y="1656" width="144" height="264"/>

      <!-- Center-right tall antenna tower -->
      <rect x="636" y="1584" width="108" height="336"/>
      <rect x="666" y="1560" width="48" height="24"/>
      <rect x="687" y="1536" width="6" height="24"/>

      <!-- Right slanted tower -->
      <rect x="780" y="1620" width="120" height="300"/>
      <polygon points="780,1620 900,1584 900,1620"/>

      <!-- Far right block -->
      <rect x="936" y="1644" width="144" height="276"/>
    </g>

    <!-- Subtle far-layer top rim highlight -->
    <g fill="#31336E">
      <rect x="180" y="1644" width="120" height="6"/>
      <rect x="210" y="1620" width="60" height="6"/>
      <rect x="468" y="1656" width="144" height="6"/>
      <rect x="666" y="1560" width="48" height="6"/>
      <rect x="936" y="1644" width="144" height="6"/>
    </g>

    <!-- Near Layer: deep navy-indigo foreground skyline -->
    <g fill="#10122E">
      <rect x="0" y="1704" width="120" height="216"/>
      <polygon points="0,1704 0,1674 120,1704"/>

      <rect x="108" y="1668" width="132" height="252"/>
      <rect x="132" y="1644" width="84" height="24"/>
      <rect x="150" y="1614" width="6" height="30"/>

      <rect x="252" y="1728" width="144" height="192"/>

      <rect x="408" y="1680" width="108" height="240"/>
      <polygon points="408,1680 516,1644 516,1680"/>

      <rect x="528" y="1716" width="156" height="204"/>
      <rect x="576" y="1698" width="60" height="18"/>

      <rect x="696" y="1662" width="120" height="258"/>
      <rect x="744" y="1626" width="6" height="36"/>

      <rect x="828" y="1722" width="120" height="198"/>

      <rect x="960" y="1674" width="120" height="246"/>
      <polygon points="960,1674 960,1650 1080,1674"/>
    </g>

    <!-- Subtle near-layer roof edge definition -->
    <g fill="#1F224F">
      <rect x="132" y="1644" width="84" height="6"/>
      <rect x="252" y="1728" width="144" height="6"/>
      <rect x="576" y="1698" width="60" height="6"/>
      <rect x="696" y="1662" width="120" height="6"/>
      <rect x="828" y="1722" width="120" height="6"/>
    </g>

    <!-- Sparse, very gentle warm-gold lit windows (low opacity, never distracting) -->
    <g fill="#F0CF75">
      <rect x="30" y="1740" width="12" height="18" opacity="0.34"/>
      <rect x="66" y="1782" width="12" height="18" opacity="0.28"/>

      <rect x="144" y="1704" width="12" height="18" opacity="0.38"/>
      <rect x="180" y="1704" width="12" height="18" opacity="0.26"/>
      <rect x="180" y="1752" width="12" height="18" opacity="0.35"/>

      <rect x="294" y="1770" width="12" height="18" opacity="0.30"/>
      <rect x="342" y="1806" width="12" height="18" opacity="0.28"/>

      <rect x="444" y="1716" width="12" height="18" opacity="0.38"/>
      <rect x="474" y="1758" width="12" height="18" opacity="0.30"/>

      <rect x="576" y="1758" width="12" height="18" opacity="0.28"/>
      <rect x="624" y="1794" width="12" height="18" opacity="0.32"/>

      <rect x="732" y="1704" width="12" height="18" opacity="0.36"/>
      <rect x="768" y="1746" width="12" height="18" opacity="0.30"/>

      <rect x="870" y="1764" width="12" height="18" opacity="0.32"/>

      <rect x="996" y="1716" width="12" height="18" opacity="0.36"/>
      <rect x="1032" y="1764" width="12" height="18" opacity="0.28"/>
    </g>

    <!-- Quiet tiny antenna beacon dots -->
    <rect x="150" y="1608" width="6" height="6" fill="#FF6B7A" opacity="0.55"/>
    <rect x="744" y="1620" width="6" height="6" fill="#FF6B7A" opacity="0.50"/>
  </g>
</svg>
"""
    write_svg(t, "Bg_PixelArcade.svg", bg)


def main() -> None:
    build_blocky_craft()
    build_pixel_arcade()
    for theme in ("BlockyCraft", "PixelArcade"):
        files = sorted(p.name for p in (ROOT / theme).glob("*.svg"))
        print(f"Generated {len(files)} SVGs in ArtSource/Themes/{theme}/: {', '.join(files)}")


if __name__ == "__main__":
    main()
