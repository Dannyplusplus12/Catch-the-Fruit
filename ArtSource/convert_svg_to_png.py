"""Reusable SVG -> PNG batch converter for Catch the Fruit themes.

Usage:
    python ArtSource/convert_svg_to_png.py BlockyCraft PixelArcade
    python ArtSource/convert_svg_to_png.py --all

Uses headless Chrome/Edge over Chrome DevTools Protocol (CDP) via aiohttp + Pillow
(no extra packages required) to produce exact-size, true-RGBA transparent PNGs.

Pixel-art SVGs with shape-rendering="crispEdges" and an integer viewBox smaller
than the target size are rendered at the largest integer scale factor that fits
and centered on a transparent canvas (zero mixels, zero blur).
"""

from __future__ import annotations

import argparse
import asyncio
import base64
import io
import os
import re
import shutil
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET
from dataclasses import dataclass
from pathlib import Path

import aiohttp
from PIL import Image

FRUIT_NAMES = (
    "Apple",
    "Banana",
    "Orange",
    "Watermelon",
    "Strawberry",
    "GoldenStarfruit",
    "Bomb",
    "HeartPickup",
)

BROWSER_CANDIDATES = (
    r"C:\Program Files\Google\Chrome\Application\chrome.exe",
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
)

PROJECT_ROOT = Path(__file__).resolve().parent.parent
SOURCE_ROOT = PROJECT_ROOT / "ArtSource" / "Themes"
EXPORT_ROOT = PROJECT_ROOT / "Assets" / "Sprites" / "Themes"


@dataclass
class ExportJob:
    theme: str
    kind: str  # "bg", "basket", "basket_back", "fruit"
    src: Path
    dst: Path
    target_w: int
    target_h: int


def find_browser() -> str:
    for candidate in BROWSER_CANDIDATES:
        if os.path.exists(candidate):
            return candidate
    for cmd in ("chrome", "msedge", "chromium", "google-chrome"):
        found = shutil.which(cmd)
        if found:
            return found
    raise FileNotFoundError(
        "No Chrome/Edge executable found. Checked: " + ", ".join(BROWSER_CANDIDATES)
    )


def build_jobs(theme: str) -> list[ExportJob]:
    theme_dir = SOURCE_ROOT / theme
    if not theme_dir.is_dir():
        raise FileNotFoundError(f"Theme source directory not found: {theme_dir}")

    jobs: list[ExportJob] = []
    mapping = [
        ("bg", f"Bg_{theme}.svg", EXPORT_ROOT / f"Bg_{theme}.png", 1080, 1920),
        ("basket", f"Basket_{theme}.svg", EXPORT_ROOT / f"Basket_{theme}.png", 512, 280),
        (
            "basket_back",
            f"BasketBack_{theme}.svg",
            EXPORT_ROOT / f"BasketBack_{theme}.png",
            512,
            280,
        ),
    ]
    for kind, fname, dst, w, h in mapping:
        src = theme_dir / fname
        if src.is_file():
            jobs.append(ExportJob(theme, kind, src, dst, w, h))

    fruits_out = EXPORT_ROOT / f"Fruits_{theme}"
    for name in FRUIT_NAMES:
        src = theme_dir / f"{name}.svg"
        if src.is_file():
            jobs.append(ExportJob(theme, "fruit", src, fruits_out / f"{name}.png", 256, 256))

    if not jobs:
        raise FileNotFoundError(f"No recognized SVG assets found in {theme_dir}")
    return jobs


def parse_svg_meta(svg_text: str) -> tuple[bool, float | None, float | None, int | None]:
    """Return (is_crisp_edges, viewbox_w, viewbox_h, custom_pixel_scale)."""
    try:
        root = ET.fromstring(svg_text)
        crisp = root.attrib.get("shape-rendering", "").strip().lower() == "crispedges"
        raw_ps = root.attrib.get("data-pixel-scale", "").strip()
        pixel_scale = int(raw_ps) if raw_ps.isdigit() else None
        vb = root.attrib.get("viewBox", "").strip()
        if vb:
            parts = [float(p) for p in re.split(r"[\s,]+", vb) if p]
            if len(parts) == 4:
                return crisp, parts[2], parts[3], pixel_scale
        return crisp, None, None, pixel_scale
    except ET.ParseError:
        crisp = bool(re.search(r'shape-rendering\s*=\s*"crispEdges"', svg_text, re.I))
        mps = re.search(r'data-pixel-scale\s*=\s*"(\d+)"', svg_text)
        pixel_scale = int(mps.group(1)) if mps else None
        m = re.search(r'viewBox\s*=\s*"[\d.\-+]+\s+[\d.\-+]+\s+([\d.]+)\s+([\d.]+)"', svg_text)
        if m:
            return crisp, float(m.group(1)), float(m.group(2)), pixel_scale
        return crisp, None, None, pixel_scale


def compute_render_size(
    svg_text: str, target_w: int, target_h: int
) -> tuple[int, int, int]:
    """Compute (render_w, render_h, integer_scale_or_0)."""
    crisp, vw, vh, custom_scale = parse_svg_meta(svg_text)
    if crisp and vw and vh and vw < target_w and vh < target_h:
        if abs(vw - round(vw)) < 1e-6 and abs(vh - round(vh)) < 1e-6:
            max_scale = min(target_w // int(round(vw)), target_h // int(round(vh)))
            if max_scale >= 1:
                if custom_scale is not None and 1 <= custom_scale <= max_scale:
                    scale = custom_scale
                else:
                    scale = max_scale
                return int(round(vw)) * scale, int(round(vh)) * scale, scale
    return target_w, target_h, 0


def wrap_svg_html(svg_text: str, rw: int, rh: int) -> str:
    # Strip optional XML prolog so inline HTML5 SVG parses cleanly.
    body_svg = re.sub(r"<\?xml[^?]*\?>\s*", "", svg_text).strip()
    return (
        "<!doctype html><html><head><meta charset='utf-8'><style>"
        "*{margin:0;padding:0;box-sizing:border-box;}"
        f"html,body{{width:{rw}px;height:{rh}px;background:transparent;overflow:hidden;}}"
        f"svg{{display:block;width:{rw}px;height:{rh}px;}}"
        "</style></head>"
        f"<body>{body_svg}</body></html>"
    )


def validate_png(job: ExportJob, img: Image.Image) -> tuple[bool, str]:
    if img.size != (job.target_w, job.target_h):
        return False, f"wrong size {img.size}, expected {(job.target_w, job.target_h)}"
    if img.mode != "RGBA":
        return False, f"wrong mode {img.mode}, expected RGBA"

    if job.kind in ("fruit", "basket", "basket_back"):
        corner_alpha = img.getpixel((0, 0))[3]
        if corner_alpha != 0:
            return False, f"top-left corner alpha={corner_alpha} (expected 0)"

    if job.kind in ("basket", "basket_back"):
        # Measure transparency inside the interior slat/mesh region
        x0, y0, x1, y1 = 100, 80, 412, 230
        crop = img.crop((x0, y0, x1, y1))
        pixels = crop.get_flattened_data()
        total = (x1 - x0) * (y1 - y0)
        transparent = sum(1 for px in pixels if px[3] == 0)
        pct = 100.0 * transparent / total
        if pct < 15.0:
            return False, f"basket interior transparency only {pct:.1f}% (< 15%)"
        return True, f"RGBA {img.size[0]}x{img.size[1]}, corner_a=0, gaps={pct:.1f}%"

    if job.kind == "fruit":
        bbox = img.getbbox()
        bw = (bbox[2] - bbox[0]) if bbox else 0
        bh = (bbox[3] - bbox[1]) if bbox else 0
        return (
            True,
            f"RGBA {img.size[0]}x{img.size[1]}, corner_a=0, "
            f"bbox={bw}x{bh} ({bw / job.target_w * 100:.1f}%x{bh / job.target_h * 100:.1f}%)",
        )

    return True, f"RGBA {img.size[0]}x{img.size[1]}"


async def convert_jobs(jobs: list[ExportJob]) -> bool:
    browser_exe = find_browser()
    user_dir = tempfile.mkdtemp(prefix="ctf_svg2png_")
    proc = subprocess.Popen(
        [
            browser_exe,
            "--headless=new",
            "--disable-gpu",
            "--no-sandbox",
            "--disable-dev-shm-usage",
            "--remote-debugging-port=0",
            f"--user-data-dir={user_dir}",
            "--hide-scrollbars",
            "--force-device-scale-factor=1",
            "about:blank",
        ],
        stdout=subprocess.PIPE,
        stderr=subprocess.PIPE,
        text=True,
    )

    all_ok = True
    try:
        ws_url = None
        while True:
            line = proc.stderr.readline()
            if not line:
                break
            m = re.search(r"(ws://127\.0\.0\.1:\d+/devtools/browser/\S+)", line)
            if m:
                ws_url = m.group(1)
                break
        if not ws_url:
            raise RuntimeError("Failed to read DevTools WebSocket URL from headless browser.")

        port = re.search(r":(\d+)/", ws_url).group(1)
        async with aiohttp.ClientSession() as session:
            async with session.get(f"http://127.0.0.1:{port}/json") as resp:
                targets = await resp.json()
            page_ws = next(t["webSocketDebuggerUrl"] for t in targets if t["type"] == "page")

            async with session.ws_connect(page_ws, max_msg_size=64 * 1024 * 1024) as ws:
                msg_id = 0

                async def cdp(method: str, params: dict | None = None) -> dict:
                    nonlocal msg_id
                    msg_id += 1
                    cur_id = msg_id
                    await ws.send_json({"id": cur_id, "method": method, "params": params or {}})
                    while True:
                        data = await ws.receive_json()
                        if data.get("id") == cur_id:
                            if "error" in data:
                                raise RuntimeError(f"CDP {method} failed: {data['error']}")
                            return data.get("result", {})

                await cdp("Page.enable")
                await cdp(
                    "Emulation.setDefaultBackgroundColorOverride",
                    {"color": {"r": 0, "g": 0, "b": 0, "a": 0}},
                )
                frame_id = (await cdp("Page.getFrameTree"))["frameTree"]["frame"]["id"]

                for job in jobs:
                    svg_text = job.src.read_text(encoding="utf-8")
                    rw, rh, scale = compute_render_size(svg_text, job.target_w, job.target_h)
                    await cdp(
                        "Emulation.setDeviceMetricsOverride",
                        {
                            "width": rw,
                            "height": rh,
                            "deviceScaleFactor": 1,
                            "mobile": False,
                        },
                    )
                    html = wrap_svg_html(svg_text, rw, rh)
                    await cdp("Page.setDocumentContent", {"frameId": frame_id, "html": html})
                    await asyncio.sleep(0.03)

                    shot = await cdp(
                        "Page.captureScreenshot",
                        {
                            "format": "png",
                            "omitBackground": True,
                            "fromSurface": True,
                            "clip": {
                                "x": 0,
                                "y": 0,
                                "width": rw,
                                "height": rh,
                                "scale": 1,
                            },
                        },
                    )
                    rendered = Image.open(
                        io.BytesIO(base64.b64decode(shot["data"]))
                    ).convert("RGBA")

                    if rendered.size != (job.target_w, job.target_h):
                        canvas = Image.new("RGBA", (job.target_w, job.target_h), (0, 0, 0, 0))
                        ox = (job.target_w - rw) // 2
                        oy = (job.target_h - rh) // 2
                        canvas.paste(rendered, (ox, oy))
                        final_img = canvas
                    else:
                        final_img = rendered

                    job.dst.parent.mkdir(parents=True, exist_ok=True)
                    final_img.save(job.dst, format="PNG", optimize=True)

                    ok, msg = validate_png(job, final_img)
                    scale_tag = f"{scale}x" if scale else "1:1"
                    rel_dst = job.dst.relative_to(PROJECT_ROOT)
                    status = "OK" if ok else "FAIL"
                    print(f"[{status}] {rel_dst} ({scale_tag}) — {msg}")
                    if not ok:
                        all_ok = False
    finally:
        proc.terminate()
        try:
            proc.wait(timeout=5)
        except subprocess.TimeoutExpired:
            proc.kill()
        shutil.rmtree(user_dir, ignore_errors=True)

    return all_ok


def main() -> int:
    parser = argparse.ArgumentParser(
        description="Convert theme SVG assets under ArtSource/Themes/<PascalName>/ to Unity PNGs."
    )
    parser.add_argument("themes", nargs="*", help="Theme folder names (e.g. BlockyCraft PixelArcade)")
    parser.add_argument("--all", action="store_true", help="Convert all theme subfolders")
    args = parser.parse_args()

    if args.all:
        if not SOURCE_ROOT.is_dir():
            print(f"No source directory found: {SOURCE_ROOT}", file=sys.stderr)
            return 1
        themes = sorted(p.name for p in SOURCE_ROOT.iterdir() if p.is_dir())
    else:
        themes = args.themes

    if not themes:
        parser.print_help()
        return 1

    jobs: list[ExportJob] = []
    for theme in themes:
        jobs.extend(build_jobs(theme))

    print(f"Converting {len(jobs)} SVG asset(s) across {len(themes)} theme(s)...")
    ok = asyncio.run(convert_jobs(jobs))
    return 0 if ok else 2


if __name__ == "__main__":
    raise SystemExit(main())
