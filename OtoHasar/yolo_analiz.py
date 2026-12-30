import json
import os
import sys
import tempfile
import time

# Ultralytics ayar dizinini yazilabilir gecici klasore yonlendir ve gereksiz ciktilari kapat
os.environ.setdefault("YOLO_CONFIG_DIR", os.path.join(tempfile.gettempdir(), "otohasar_yolo_cfg"))
os.environ.setdefault("YOLO_VERBOSE", "False")

REAL_STDOUT = sys.stdout
try:
    REAL_STDOUT.reconfigure(encoding="utf-8")
except Exception:
    pass

# Kutuphane import ve model ciktilarinin JSON stdout akisini kirletmesini engelle
sys.stdout = sys.stderr

ETIKET_CEVIRI = {
    "scratch": "Çizik",
    "scratches": "Çizik",
    "dent": "Göçük",
    "dents": "Göçük",
    "crack": "Çatlak / Kırık",
    "cracks": "Çatlak / Kırık",
    "shattered glass": "Cam Kırığı",
    "glass shatter": "Cam Kırığı",
    "broken glass": "Cam Kırığı",
    "broken lamp": "Kırık Far / Lamba",
    "lamp broken": "Kırık Far / Lamba",
    "headlight": "Far Bölgesi",
    "bumper": "Tampon",
    "hood": "Kaput",
    "door": "Kapı",
    "fender": "Çamurluk",
    "flat tire": "Patlak / İnik Lastik",
    "car": "Araç Bölgesi",
    "truck": "Ağır Araç Bölgesi",
    "bus": "Otobüs Bölgesi",
}


def json_yaz(veri: dict, cikis_kodu: int = 0) -> None:
    REAL_STDOUT.write(json.dumps(veri, ensure_ascii=False) + "\n")
    REAL_STDOUT.flush()
    sys.exit(cikis_kodu)


def etiket_normalize(etiket: str) -> str:
    return " ".join(etiket.strip().lower().replace("_", " ").replace("-", " ").split())


def etiket_turkcelestir(etiket: str) -> str:
    temiz = etiket.strip()
    anahtar = etiket_normalize(temiz)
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


def saglik_kontrolu(model_yolu: str) -> None:
    try:
        import ultralytics
        from ultralytics import YOLO
    except Exception as exc:
        json_yaz({
            "ok": False,
            "hata": f"ultralytics paketi yüklenemedi: {exc}",
            "model_var": os.path.exists(model_yolu),
            "model_yolu": model_yolu,
            "siniflar": [],
        }, 1)

    model_var = os.path.exists(model_yolu)
    siniflar = []
    hata = None
    if model_var:
        try:
            model = YOLO(model_yolu)
            if isinstance(model.names, dict):
                siniflar = [str(model.names[k]) for k in sorted(model.names.keys())]
            elif isinstance(model.names, list):
                siniflar = [str(x) for x in model.names]
        except Exception as exc:
            hata = f"Model okunamadı: {exc}"

    sonuc = {
        "ok": model_var and hata is None,
        "ultralytics": str(getattr(ultralytics, "__version__", "bilinmiyor")),
        "model_var": model_var,
        "model_yolu": model_yolu,
        "siniflar": siniflar,
    }
    if hata:
        sonuc["hata"] = hata
    elif not model_var:
        sonuc["hata"] = f"Model dosyası bulunamadı: {model_yolu}"

    json_yaz(sonuc, 0 if sonuc["ok"] else 1)


def main() -> None:
    klasor = os.path.dirname(os.path.abspath(__file__))
    varsayilan_model = os.path.join(klasor, "trained.pt")

    if len(sys.argv) < 2:
        json_yaz({"ok": False, "hata": "Görsel yolu belirtilmedi."}, 1)

    if sys.argv[1].strip().lower() == "--check":
        model_yolu = sys.argv[2] if len(sys.argv) > 2 and sys.argv[2].strip() else varsayilan_model
        saglik_kontrolu(model_yolu)
        return

    gorsel_yolu = sys.argv[1]
    model_yolu = sys.argv[2] if len(sys.argv) > 2 and sys.argv[2].strip() else varsayilan_model
    conf_esigi = conf_ayikla(sys.argv[3]) if len(sys.argv) > 3 else 0.25

    if not os.path.exists(gorsel_yolu):
        json_yaz({"ok": False, "hata": f"Görsel dosyası bulunamadı: {gorsel_yolu}"}, 1)

    if not os.path.exists(model_yolu):
        json_yaz({"ok": False, "hata": f"Model dosyası bulunamadı: {model_yolu}"}, 1)

    try:
        from PIL import Image, ImageOps
        from ultralytics import YOLO

        baslangic = time.perf_counter()

        with Image.open(gorsel_yolu) as ham_img:
            img = ImageOps.exif_transpose(ham_img).convert("RGB")
            gorsel_w, gorsel_h = img.size

        model = YOLO(model_yolu)
        sonuclar = model(img, conf=conf_esigi, verbose=False)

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

                x1 = max(0.0, min(float(x1), float(gorsel_w)))
                y1 = max(0.0, min(float(y1), float(gorsel_h)))
                x2 = max(x1 + 1.0, min(float(x2), float(gorsel_w)))
                y2 = max(y1 + 1.0, min(float(y2), float(gorsel_h)))

                w = float(max(1.0, x2 - x1))
                h = float(max(1.0, y2 - y1))
                cx = x1 + (w / 2.0)
                cy = y1 + (h / 2.0)

                tespitler.append({
                    "tur": etiket_turkcelestir(ham_etiket),
                    "ham_etiket": ham_etiket,
                    "konum": konum_hesapla(cx, cy, float(gorsel_w), float(gorsel_h)),
                    "guven": round(conf, 4),
                    "x": round(x1, 2),
                    "y": round(y1, 2),
                    "w": round(w, 2),
                    "h": round(h, 2),
                })

        tespitler.sort(key=lambda t: t["guven"], reverse=True)
        sure_ms = int((time.perf_counter() - baslangic) * 1000)

        json_yaz({
            "ok": True,
            "model": os.path.basename(model_yolu),
            "sure_ms": sure_ms,
            "gorsel_w": int(gorsel_w),
            "gorsel_h": int(gorsel_h),
            "tespitler": tespitler,
        }, 0)
    except Exception as exc:
        json_yaz({"ok": False, "hata": str(exc)}, 1)


if __name__ == "__main__":
    main()
