"""One source of truth for new Beta profiles (never used to reset existing saves)."""
from typing import Any


def default_save_data(commander_name: str = "Commander") -> dict[str, Any]:
    return {
        "credits": 1500, "crystals": 100, "fCores": 2, "inventorySlots": 10,
        "unicornSkin": 0, "rougeSkin": 0, "extremeSkin": 0, "schema": 4,
        "purchases": 0, "uses": 0, "upgrades": 0, "victories": 0,
        "commanderLevel": 1, "commanderXp": 0, "commanderName": commander_name,
        "activeGundam": "Extreme", "preferredLanguage": "vi", "language": "vi",
        "tutorialStatus": 0, "tutorialFlags": [], "clearedStages": [],
        "items": [{"id": "xp_chip", "count": 3}, {"id": "credit_cache", "count": 1},
                  {"id": "assault_module", "count": 1}],
        "units": [], "claims": [], "history": [], "gundams": ["Extreme"],
        "skins": [], "rewardClaims": [],
    }
