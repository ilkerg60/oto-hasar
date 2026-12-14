import sys
import json
import os
from PIL import Image
from ultralytics import YOLO


ETIKET_CEVIRI = {
    "scratch": "Çizik",
    "scratches": "Çizik",
    "dent": "Göçük",
    "dents": "Göçük",
    "crack": "Çatlak / Kırık",
    "cracks": "Çatlak / Kırık",
    "glass shatter": "Cam Kırığı",
    "broken glass": "Cam Kırığı",
    "lamp broken": "Kırık Far / Lambası",
    "headlight": "Far Bölgesi",
    "bumper": "Tampon",
    "hood": "Kaput",
    "door": "Kapı",
    "fender": "Çamurluk",
    "flat_tire": "Patlak / İnik Lastik",
    "flat tire": "Patlak / İnik Lastik",
    "car": "Araç Bölgesi",
    "truck": "Ağır Araç Bölgesi",
    "bus": "Otobüs Bölgesi",
}


def etiket_turkcelestir(etiket: str) -> str:
    temiz = etiket.strip()
    anahtar = temiz.lower()
    if anahtar in ETIKET_CEVIRI:
        return ETIKET_CEVIRI[anahtar]
    for ing, tr in ETIKET_CEVIRI.items():
        if ing in anahtar:
            return tr
    return temiz if temiz else "Tespit"


def konum_hesapla(cx: float, cy: float, genislik: float, yukseklik: float) -> str:
    if genislik <= 0 or yukseklik <= 0:
        return "Görsel Bölgesi"

    oran_x = cx / genislik
    oran_y = cy / yukseklik

    if oran_x < 0.33:
        yatay = "Sol"
    elif oran_x > 0.67:
        yatay = "Sağ"
    else:
        yatay = "Orta"

    if oran_y < 0.33:
        dikey = "Üst"
    elif oran_y > 0.67:
        dikey = "Alt"
    else:
        dikey = "Orta"

    if yatay == "Orta" and dikey == "Orta":
        return "Merkez / Kaporta"

    return f"{yatay} {dikey}"


def conf_ayikla(arguman: str) -> float:
    try:
        deger = float(arguman.replace(",", "."))
        if 0.01 <= deger <= 0.99:
            return deger
    except ValueError:
        pass
    return 0.25


def main():
    if len(sys.argv) < 2:
        print(json.dumps([]))
        return

    gorsel_yolu = sys.argv[1]
    klasor = os.path.dirname(os.path.abspath(__file__))
    varsayilan_model = os.path.join(klasor, "trained.pt")
    model_yolu = sys.argv[2] if len(sys.argv) > 2 and sys.argv[2].strip() else varsayilan_model
    conf_esigi = conf_ayikla(sys.argv[3]) if len(sys.argv) > 3 else 0.25

    if not os.path.exists(gorsel_yolu):
        print(json.dumps([]))
        return

    with Image.open(gorsel_yolu) as img:
        gorsel_w, gorsel_h = img.size

    model = YOLO(model_yolu)
    sonuclar = model(gorsel_yolu, conf=conf_esigi, verbose=False)

    tespitler = []
    for r in sonuclar:
        names = r.names
        if r.boxes is None:
            continue
        for box in r.boxes:
            x1, y1, x2, y2 = box.xyxy[0].tolist()
            conf = float(box.conf[0].item())
            cls_id = int(box.cls[0].item())
            ham_etiket = str(names.get(cls_id, f"Sinif_{cls_id}"))

            w = float(max(1.0, x2 - x1))
            h = float(max(1.0, y2 - y1))
            cx = float(x1) + (w / 2.0)
            cy = float(y1) + (h / 2.0)

            tespitler.append({
                "tur": etiket_turkcelestir(ham_etiket),
                "konum": konum_hesapla(cx, cy, float(gorsel_w), float(gorsel_h)),
                "guven": round(conf, 2),
                "x": float(x1),
                "y": float(y1),
                "w": w,
                "h": h
            })

    print(json.dumps(tespitler, ensure_ascii=False))


if __name__ == "__main__":
    main()