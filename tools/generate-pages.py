"""Regenerate static GitHub Pages links after changing the README headings."""
from html import escape
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / "docs"
BASE = "https://github.com/ParusuRblx/TeToraLink/blob/main/"


def headings():
    en = (ROOT / "README.md").read_text(encoding="utf-8")
    ja = (ROOT / "README.jp.md").read_text(encoding="utf-8")
    titles = re.findall(r"^(#+) (.+)$", en, re.M)
    translations = re.findall(r'^<a name="([a-z0-9-]+)"></a>\s*\n(#+) (.+)$', ja, re.M)
    if not titles or len(titles) != len(translations) or len(titles) != len(re.findall(r"^#+ ", ja, re.M)):
        raise ValueError("Each English heading needs a matching Japanese heading and anchor.")
    seen = {"install", "images", "ja"}
    for (level, title), (slug, jp_level, jp_title) in zip(titles, translations):
        expected = re.sub(r"[^a-z0-9 -]", "", title.lower()).replace(" ", "-")
        if slug != expected or level != jp_level or slug in seen:
            raise ValueError(f"Check heading and anchor: {title} / {slug}")
        seen.add(slug)
        yield len(level), slug, title, jp_title


def redirect(lang, slug, title):
    page = "README.jp.md" if lang == "ja" else "README.md"
    url = BASE + page + "#" + slug
    folder = DOCS / ("ja" if lang == "ja" else "") / slug
    folder.mkdir(parents=True, exist_ok=True)
    label = escape(title)
    (folder / "index.html").write_text(f"""<!doctype html>
<html lang="{lang}">
<head>
  <meta charset="utf-8">
  <meta http-equiv="refresh" content="0; url={url}">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <link rel="canonical" href="{url}">
  <title>{label} · TeToraLink</title>
</head>
<body>
  <p><a href="{url}">{label}</a></p>
</body>
</html>
""", encoding="utf-8")


def main():
    rows = []
    for level, slug, title, jp_title in list(headings()):
        redirect("en", slug, title)
        redirect("ja", slug, jp_title)
        rows.append(f'    <div class="level-{level}"><a href="{slug}">{escape(title)}</a>'
                    f'<a lang="ja" href="ja/{slug}">{escape(jp_title)}</a></div>')
    template = (ROOT / "tools/pages-index.html.in").read_text(encoding="utf-8")
    (DOCS / "index.html").write_text(template.replace("<!-- headings -->", "\n".join(rows)), encoding="utf-8")


if __name__ == "__main__":
    main()
