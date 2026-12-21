"""Refresh the university wordmark on the report cover without moving it."""

from pathlib import Path
import pymupdf


REPORT = Path(__file__).with_name("AgriSense_Project_Report.pdf")


def main() -> None:
    doc = pymupdf.open(REPORT)
    page = doc[0]

    # The source course PDF contains a 323 px logo. Preserve its globe and
    # rebuild the lettering as PDF text so it stays sharp at any zoom level.
    page.draw_rect((114, 49, 220, 118), color=None, fill=(1, 1, 1), overlay=True)
    page.insert_text(
        (115, 94), "BUA", fontname="hebo", fontsize=46,
        color=(0.04, 0.23, 0.46), overlay=True,
    )
    page.insert_text(
        (116, 104), "BADR UNIVERSITY IN ASSIUT", fontname="hebo", fontsize=5.9,
        color=(0.13, 0.20, 0.30), overlay=True,
    )
    page.insert_htmlbox(
        (115, 105, 211, 118),
        '<div dir="rtl" style="font-family: Arial; font-size: 9pt; '
        'color: #26394f; text-align: right;">جامعة بدر بأسيوط</div>',
        overlay=True,
    )

    updated = REPORT.with_name("AgriSense_Project_Report.logo-updated.pdf")
    doc.save(updated, garbage=4, deflate=True)
    doc.close()
    updated.replace(REPORT)


if __name__ == "__main__":
    main()
