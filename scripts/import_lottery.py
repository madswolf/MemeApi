import json
import mimetypes
import os
import sys
from pathlib import Path

import requests
from dotenv import load_dotenv

load_dotenv()

API_HOST = os.environ["API_HOST"].rstrip("/")
HEADERS = {"Bot_Secret": os.environ["BOT_SECRET"]}


def load_definition(folder: Path) -> dict:
    definition = json.loads((folder / "lottery.json").read_text(encoding="utf-8"))
    errors = []
    if not definition.get("lotteryName"):
        errors.append("lotteryName is required")
    if int(definition.get("ticketCost", 0)) <= 0:
        errors.append("ticketCost must be positive")
    for bracket in definition.get("brackets", []):
        name = bracket.get("bracketName")
        if int(bracket.get("probabilityWeight", 0)) <= 0:
            errors.append(f"bracket {name!r}: probabilityWeight must be positive")
        for item in bracket.get("items", []):
            if int(item.get("itemCount", 0)) <= 0:
                errors.append(f"item {item.get('itemName')!r}: itemCount must be positive")
            for key in ("itemThumbnail", "itemImage"):
                if key == "itemImage" and key not in item:
                    continue
                if not (folder / "images" / item.get(key, "")).is_file():
                    errors.append(f"item {item.get('itemName')!r}: {key} {item.get(key)!r} not found in images/")
    if not definition.get("brackets"):
        errors.append("at least one bracket is required")
    if errors:
        sys.exit("Invalid definition:\n  " + "\n  ".join(errors))
    return definition


def image_part(path: Path) -> tuple:
    return (path.name, path.read_bytes(), mimetypes.guess_type(path.name)[0] or "application/octet-stream")


def main() -> None:
    folder = Path(sys.argv[1] if len(sys.argv) > 1 else ".")
    definition = load_definition(folder)

    response = requests.post(
        f"{API_HOST}/lotteries",
        headers=HEADERS,
        json={
            "lotteryName": definition["lotteryName"],
            "ticketCost": definition["ticketCost"],
            "brackets": [
                {k: v for k, v in bracket.items() if k != "items"}
                for bracket in definition["brackets"]
            ],
        },
    )
    response.raise_for_status()
    lottery = response.json()
    print(f"created lottery {lottery['id']}")

    bracket_ids = {b["name"]: b["id"] for b in lottery["brackets"]}
    for bracket in definition["brackets"]:
        for item in bracket.get("items", []):
            files = {"ItemThumbnail": image_part(folder / "images" / item["itemThumbnail"])}
            if "itemImage" in item:
                files["ItemImage"] = image_part(folder / "images" / item["itemImage"])
            response = requests.post(
                f"{API_HOST}/lotteries/{bracket_ids[bracket['bracketName']]}/items",
                headers=HEADERS,
                data={"ItemName": item["itemName"], "ItemCount": item["itemCount"]},
                files=files,
            )
            if not response.ok:
                sys.exit(f"failed on {item['itemName']!r} ({response.status_code}): {response.text}\n"
                         f"lottery {lottery['id']} is half-built and still Initialized")
            print(f"  added {item['itemName']}")

    print("done; lottery is still Initialized, open it via POST /lotteries/{id}/SetStatus")


if __name__ == "__main__":
    main()
