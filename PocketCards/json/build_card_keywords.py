"""카드-키워드 매핑(card-keywords.json) 생성 스크립트.

사용법:
  python build_card_keywords.py <ptcgp-data 폴더> <pokemon-tcg-pocket-database 폴더>
keywords.json과 같은 폴더에 두고 실행하면 card-keywords.json을 만든다.
"""
import glob, json, os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))


def load(path):
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def effects(card):
    r = [a.get("effect") for a in card.get("attacks") or []]
    r += [(card.get("ability") or {}).get("effect"), card.get("trainer_effect")]
    return [s.replace("’", "'").replace("−", "-").replace("Pokemon", "Pokémon") for s in r if s]


def main(effect_repo, name_repo):
    rules = load(os.path.join(HERE, "keywords.json"))
    compiled = [(r, re.compile(r["pattern"]), re.compile(r["exclude"]) if "exclude" in r else None)
                for r in rules if "pattern" in r]
    id_by_name = {r["name"]: r["id"] for r in rules}
    order = {r["id"]: i for i, r in enumerate(rules)}

    # 세트-번호 → 게임 카드 ID, 한국어 이름
    prints = {}
    for c in load(os.path.join(name_repo, "dist", "cards.ko.json")):
        m = re.match(r"c(PK|TR)_\d{2}_(\d{6})_\d{2}", c["image"])
        prints[(c["set"], c["number"])] = (f"{m[1]}_{m[2]}", c["name"])

    # SP1의 뮤 3장은 저장소마다 번호가 다르다: ptcgp-data 28, 29, 30 = cards.ko.json -3, -2, -1
    for n in (1, 2, 3):
        if ("SP1", -n) in prints:
            prints.setdefault(("SP1", 31 - n), prints[("SP1", -n)])

    result = {}
    for path in glob.glob(os.path.join(effect_repo, "data", "cards", "*.json")):
        card = load(path)
        found = {prints[(re.sub(r"^P-", "PROMO-", v["set"]), v["number"])] for v in card["versions"]}
        if len(found) != 1:
            raise SystemExit(f"카드 ID를 하나로 정할 수 없음: {path} {found}")
        card_id, name = found.pop()
        if card_id in result:
            raise SystemExit(f"카드 ID 중복: {card_id}")
        texts, ids = effects(card), set()
        for rule, inc, exc in compiled:
            if any(inc.search(t) and not (exc and exc.search(t)) for t in texts):
                ids.add(rule["id"])
                if "parent" in rule:
                    ids.add(id_by_name[rule["parent"]])
        result[card_id] = {"cardId": card_id, "name": name, "keywords": sorted(ids, key=order.get)}

    rows = [result[k] for k in sorted(result)]
    with open(os.path.join(HERE, "card-keywords.json"), "w", encoding="utf-8") as f:
        f.write("[\n" + ",\n".join(json.dumps(r, ensure_ascii=False) for r in rows) + "\n]\n")

    missing = {c for c, _ in prints.values()} - set(result)
    print(f"카드 {len(rows)}종, 키워드 있음 {sum(bool(r['keywords']) for r in rows)}종, "
          f"연결 {sum(len(r['keywords']) for r in rows)}건, 효과 데이터 없는 카드 {len(missing)}종")
    for r in rules:
        n = sum(r["id"] in x["keywords"] for x in rows)
        if "count" in r and n != r["count"]:
            print(f"개수 차이: {r['name']} {r['count']} → {n}")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    main(*sys.argv[1:])
