// BelediyeBaşvuru %60 sunumu — docs/teslim/sunum.md'den üretilir.
// Kullanım: npm i pptxgenjs && node sunum.js <cikti.pptx>
const pptxgen = require('pptxgenjs');
// Tema renklerini yazmak isteğe bağlı: PPTX_SKILL ortam değişkeni apply_theme.js'in klasörünü gösterirse kullanılır.
let applyTheme = async () => {};
try { ({ applyTheme } = require(process.env.PPTX_SKILL + '/scripts/apply_theme.js')); } catch { }

const CIKTI = process.argv[2];
const pres = new pptxgen();
pres.layout = 'LAYOUT_16x9'; // 10 x 5.625
pres.title = 'BelediyeBaşvuru — %60 Ara Teslim';
pres.author = 'BelediyeBaşvuru ekibi';

const THEME = {
  name: 'BelediyeBasvuru',
  headFontFace: 'Cambria',
  bodyFontFace: 'Calibri',
  colors: {
    dk1: '1B2A33', lt1: 'FFFFFF', dk2: '14394A', lt2: 'EEF4F5',
    accent1: '1F6F8B', accent2: '2F8A5B', accent3: 'C0622B', accent4: '6B4FA0', accent5: 'B23A5A', accent6: 'E0A23A',
    hlink: '1F6F8B', folHlink: '6B4FA0'
  }
};
pres.theme = { headFontFace: 'Cambria', bodyFontFace: 'Calibri' };

const K = { koyu: '14394A', metin: '1B2A33', gri: '5C6B73', acik: 'EEF4F5', cizgi: 'C9D6DB', beyaz: 'FFFFFF', vurgu: 'E0A23A', iyi: '2F8A5B', kotu: 'B23A3A' };
const KISI = {
  'Buğra':    { renk: '1F6F8B' },
  'Süleyman': { renk: '2F8A5B' },
  'Ahmet':    { renk: 'C0622B' },
  'Yusuf':    { renk: '6B4FA0' },
  'Serhat':   { renk: 'B23A5A' },
};

// ---- Düzenler (layout) ----
pres.defineSlideMaster({
  title: 'KOYU',
  background: { color: K.koyu },
  objects: [],
});
pres.defineSlideMaster({
  title: 'ICERIK',
  background: { color: K.beyaz },
  margin: [0.4, 0.5, 0.45, 0.5],
  objects: [
    { placeholder: { options: { name: 'title', type: 'title', x: 0.5, y: 0.3, w: 7.0, h: 0.7, fontFace: 'Cambria', fontSize: 26, bold: true, color: K.koyu, valign: 'middle', align: 'left', margin: 0 }, text: '' } },
    { text: { text: 'BelediyeBaşvuru · %60 Ara Teslim', options: { x: 0.5, y: 5.25, w: 5, h: 0.25, fontSize: 9, color: '8A989E', margin: 0 } } },
  ],
  slideNumber: { x: 9.0, y: 5.25, w: 0.5, h: 0.25, fontSize: 9, color: '8A989E', align: 'right' },
});

// ---- Yardımcılar ----
function konusmaci(s, ad, zaman) {
  const r = KISI[ad].renk;
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 7.75, y: 0.4, w: 1.75, h: 0.5, rectRadius: 0.25, fill: { color: r }, line: { color: r }, objectName: 'Konuşmacı' });
  s.addText([{ text: ad, options: { bold: true, fontSize: 13, breakLine: true } }, { text: zaman, options: { fontSize: 9 } }],
    { x: 7.75, y: 0.4, w: 1.75, h: 0.5, align: 'center', valign: 'middle', color: K.beyaz, margin: 0, isTextBox: true, objectName: 'Konuşmacı adı' });
}
function kart(s, x, y, w, h, baslik, metin, renk, opt = {}) {
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y, w, h, rectRadius: 0.08, fill: { color: opt.zemin || K.acik }, line: { color: opt.zemin || K.acik }, objectName: 'Kart ' + baslik });
  const parca = [];
  if (baslik) parca.push({ text: baslik, options: { bold: true, fontSize: opt.bBoyut || 14, color: renk || K.koyu, breakLine: !!metin } });
  if (metin) parca.push({ text: metin, options: { fontSize: opt.boyut || 12, color: K.metin } });
  s.addText(parca, { x: x + 0.15, y: y + 0.1, w: w - 0.3, h: h - 0.2, valign: opt.valign || 'top', margin: 0, paraSpaceAfter: 3, isTextBox: true, objectName: 'Kart metni ' + baslik });
}
function daire(s, x, y, d, icerik, renk, boyut = 16) {
  s.addShape(pres.shapes.OVAL, { x, y, w: d, h: d, fill: { color: renk }, line: { color: renk }, objectName: 'Daire ' + icerik });
  s.addText(String(icerik), { x, y, w: d, h: d, align: 'center', valign: 'middle', bold: true, fontSize: boyut, color: K.beyaz, margin: 0, isTextBox: true, objectName: 'Daire metni ' + icerik });
}
function ok(s, x, y, w, h, renk = '8A989E', opt = {}) {
  s.addShape(pres.shapes.LINE, { x, y, w, h, flipH: !!opt.flipH, flipV: !!opt.flipV, line: { color: renk, width: opt.kalin || 1.5, endArrowType: opt.okYok ? undefined : 'triangle', dashType: opt.kesik ? 'dash' : 'solid' }, objectName: 'Ok' });
}
function kutu(s, x, y, w, h, metin, renk, opt = {}) {
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y, w, h, rectRadius: 0.06, fill: { color: opt.dolgu || renk }, line: { color: renk, width: 1.25 }, objectName: 'Kutu ' + metin });
  s.addText(metin, { x, y, w, h, align: 'center', valign: 'middle', fontSize: opt.boyut || 12, bold: opt.kalin !== false, color: opt.yazi || K.beyaz, margin: 2, isTextBox: true, objectName: 'Kutu metni ' + metin });
}
function dosya(s, x, y, w, metin) {
  s.addText(metin, { x, y, w, h: 0.3, fontFace: 'Consolas', fontSize: 10, color: K.gri, margin: 0, isTextBox: true, objectName: 'Dosya yolu' });
}
function icerik(bolum) { return pres.addSlide({ masterName: 'ICERIK', sectionTitle: bolum }); }

// =============== 1. Kapak ===============
pres.addSection({ title: 'Buğra — açılış' });
let s = pres.addSlide({ masterName: 'KOYU', sectionTitle: 'Buğra — açılış' });
s.addText('BelediyeBaşvuru', { x: 0.6, y: 1.0, w: 8.8, h: 0.9, fontFace: 'Cambria', fontSize: 44, bold: true, color: K.beyaz, margin: 0, isTextBox: true });
s.addText('Batman Belediyesi Vatandaş Talep ve Şikâyet Portalı', { x: 0.6, y: 1.9, w: 8.8, h: 0.5, fontSize: 20, color: 'CFE3EA', margin: 0, isTextBox: true });
s.addText([{ text: '%60 Ara Teslim', options: { bold: true, color: K.vurgu } }, { text: '  ·  7 Aralık 2026', options: { color: 'CFE3EA' } }],
  { x: 0.6, y: 2.45, w: 8.8, h: 0.4, fontSize: 16, margin: 0, isTextBox: true });
const ekip = [['Buğra Doğan', 'Buğra'], ['Süleyman Aydoğdu', 'Süleyman'], ['M. Ahmet Cihan', 'Ahmet'], ['Yusuf Demir', 'Yusuf'], ['Serhat Nas', 'Serhat']];
ekip.forEach(([ad, k], i) => {
  const x = 0.6 + i * 1.78;
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y: 3.85, w: 1.62, h: 0.62, rectRadius: 0.31, fill: { color: KISI[k].renk }, line: { color: KISI[k].renk }, objectName: 'Ekip ' + ad });
  s.addText(ad, { x, y: 3.85, w: 1.62, h: 0.62, align: 'center', valign: 'middle', fontSize: 12, bold: true, color: K.beyaz, margin: 0, isTextBox: true });
});
s.addText('20 dakika · 5 konuşmacı · her üye kendi yazdığı bölümü anlatır', { x: 0.6, y: 4.65, w: 8.8, h: 0.35, fontSize: 12, italic: true, color: '9FBFCB', margin: 0, isTextBox: true });
s.addNotes('Buğra (0:00): Merhaba, biz BelediyeBaşvuru ekibiyiz. Bugün %60 sürümümüzü 20 dakikada anlatacağız; her ekip üyesi kendi yazdığı bölümü anlatacak.');

// =============== 2. Problem ve çözüm ===============
s = icerik('Buğra — açılış');
s.addText('Sorun ve çözüm: izlenebilir başvuru', { placeholder: 'title' });
konusmaci(s, 'Buğra', '0:00–4:00');
const akis = [
  ['Vatandaş bildirir', 'Fotoğraf + harita konumu, takip numarası alır'],
  ['Sistem atar', 'Kategoriye göre ilgili müdürlüğe otomatik'],
  ['Personel işler', 'Yalnız kendi biriminin işleri, her adıma not'],
  ['Vatandaş izler', 'Girişsiz (takip no + tel. son 4) ya da Başvurularım'],
  ['Yönetici görür', 'G1–G5 göstergeleri, kullanıcı ve rol yönetimi'],
];
akis.forEach(([b, m], i) => {
  const x = 0.5 + i * 1.84;
  daire(s, x + 0.5, 1.35, 0.7, i + 1, KISI['Buğra'].renk, 20);
  if (i < 4) ok(s, x + 1.28, 1.7, 0.72, 0);
  kart(s, x, 2.25, 1.7, 1.75, b, m, KISI['Buğra'].renk, { boyut: 12, bBoyut: 13 });
});
s.addText('ALO 153 ile bildirilen sorunlar kayıt dışı kalıyor; vatandaş sonucu göremiyor. Portal bunu uçtan uca izlenebilir yapar.',
  { x: 0.5, y: 4.3, w: 9.0, h: 0.6, fontSize: 13, italic: true, color: K.gri, margin: 0, isTextBox: true });
s.addNotes('Buğra: ALO 153\'e telefonla bildirilen sorunlar kayıt dışı kalıyor ve vatandaş sonucu takip edemiyor. Biz bunu uçtan uca izlenebilir hâle getirdik. Beş rolü soldan sağa okuyun: vatandaş bildirir, sistem atar, personel işler, vatandaş izler, yönetici görür.');

// =============== 3. Süreç modeli ===============
s = icerik('Buğra — açılış');
s.addText('Süreç modeli: artımlı geliştirme', { placeholder: 'title' });
konusmaci(s, 'Buğra', '0:00–4:00');
const evreler = [
  ['Evre 0', '19 Eki – 1 Kas', 'Planlama + çözümleme → Kontrol 1', 'A9BCC4', K.metin],
  ['Artım 1', '2 Kas – 5 Ara', 'Temel akış → bugün, %60', KISI['Buğra'].renk, K.beyaz],
  ['Artım 2', '7 – 21 Ara', 'Bildirim, ileri istatistik, kabul testi → %100', 'D5E1E5', K.metin],
];
s.addShape(pres.shapes.LINE, { x: 0.5, y: 1.75, w: 9.0, h: 0, line: { color: K.cizgi, width: 3 }, objectName: 'Zaman çizgisi' });
evreler.forEach(([ad, tarih, ne, renk, yazi], i) => {
  const x = 0.5 + i * 3.05;
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y: 1.3, w: 2.85, h: 0.9, rectRadius: 0.1, fill: { color: renk }, line: { color: renk }, objectName: 'Evre ' + ad });
  s.addText([{ text: ad, options: { bold: true, fontSize: 16, breakLine: true } }, { text: tarih, options: { fontSize: 12 } }],
    { x, y: 1.3, w: 2.85, h: 0.9, align: 'center', valign: 'middle', color: yazi, margin: 0, isTextBox: true });
  s.addText(ne, { x, y: 2.3, w: 2.85, h: 0.6, align: 'center', fontSize: 13, color: K.metin, margin: 0, isTextBox: true });
});
s.addText('Her iş aynı yoldan geçer', { x: 0.5, y: 3.2, w: 9, h: 0.35, fontSize: 14, bold: true, color: K.koyu, margin: 0, isTextBox: true });
['Issue', 'Dal', 'Pull request', 'CI yeşil', 'Birleştirme'].forEach((a, i) => {
  const x = 0.5 + i * 1.85;
  kutu(s, x, 3.65, 1.45, 0.55, a, i === 3 ? K.iyi : K.koyu, { boyut: 13 });
  if (i < 4) ok(s, x + 1.5, 3.925, 0.3, 0);
});
s.addText('Altı yaşam döngüsü adımı korunur; gerçekleştirim iki artıma bölündü.', { x: 0.5, y: 4.45, w: 9, h: 0.4, fontSize: 13, italic: true, color: K.gri, margin: 0, isTextBox: true });
s.addNotes('Buğra: Neden artımlı? Her kontrolde çalışan bir sürüm göstermemiz gerekiyor, beş kişilik ekibiz ve gereksinimler baştan belliydi. Altı yaşam döngüsü adımını koruyoruz; gerçekleştirimi iki artıma böldük. Her iş issue, dal, PR, yeşil CI ve birleştirme yolundan geçiyor.');

// =============== 4. Mimari ===============
s = icerik('Buğra — açılış');
s.addText('Mimari: üç katman, bağımlılık içe doğru', { placeholder: 'title' });
konusmaci(s, 'Buğra', '0:00–4:00');
const katman = [
  ['Web', 'MVC controller, Razor sayfaları, güvenlik ayarları', '1F6F8B'],
  ['Infrastructure', 'EF Core, AppDbContext, servis sınıfları', '3F8FA8'],
  ['Core', 'İş kuralları, DTO, arayüzler — kütüphanesiz saf C#', '14394A'],
];
katman.forEach(([ad, ne, renk], i) => {
  const y = 1.3 + i * 1.2;
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 0.5, y, w: 4.2, h: 0.85, rectRadius: 0.08, fill: { color: renk }, line: { color: renk }, objectName: 'Katman ' + ad });
  s.addText([{ text: ad, options: { bold: true, fontSize: 16, breakLine: true } }, { text: ne, options: { fontSize: 12 } }],
    { x: 0.65, y, w: 3.9, h: 0.85, valign: 'middle', color: K.beyaz, margin: 0, isTextBox: true });
  if (i < 2) ok(s, 2.6, y + 0.88, 0, 0.3, K.koyu);
});
kart(s, 5.1, 1.3, 4.4, 1.05, 'Arayüzle bağlı', 'Ekranlar servisleri arayüzle kullanır; hangi sınıfın verileceğine DI karar verir.', K.koyu, { zemin: K.acik });
kart(s, 5.1, 2.5, 4.4, 1.05, 'Örnek: Mock → gerçek', 'Önce Mock servisle ekranlar yazıldı, sonra tek satırla veritabanı servisine geçildi.', K.koyu, { zemin: K.acik });
kart(s, 5.1, 3.7, 4.4, 0.85, 'Test kolaylığı', 'Core saf C#: iş kuralları veritabanısız test edilir.', K.koyu, { zemin: K.acik });
dosya(s, 0.5, 4.8, 9, 'Infrastructure/DependencyInjection.cs');
s.addNotes('Buğra: İş kuralları saf C# olduğu için veritabanısız test edebiliyoruz. Dosya: Infrastructure/DependencyInjection.cs — tek satır değişti, tüm ekranlar veritabanına geçti.');

// =============== 5. Güvenlik ===============
s = icerik('Buğra — açılış');
s.addText('Güvenlik: her katmanda bir önlem', { placeholder: 'title' });
konusmaci(s, 'Buğra', '0:00–4:00');
const guv = [
  ['Kimlik', 'Parola kuralı, 5 hatada 15 dk kilit, 3 rol + politika'],
  ['CSRF', 'Tüm POST isteklerinde jeton, global filtre'],
  ['Kayıt düzeyi yetki', 'Sahip / aynı birim / yönetici; yetkisize 404'],
  ['İstek sınırı', 'Giriş, başvuru ve sorguda aşımda 429'],
  ['Oturum', 'Rol değişince eski oturum anında düşer'],
  ['Sırlar', 'Parolalar ve bağlantı bilgileri depoda yok'],
];
guv.forEach(([b, m], i) => {
  const x = 0.5 + (i % 3) * 3.05, y = 1.3 + Math.floor(i / 3) * 1.55;
  kart(s, x, y, 2.85, 1.35, b, m, KISI['Buğra'].renk, { boyut: 13, bBoyut: 15 });
});
dosya(s, 0.5, 4.5, 9, 'Core/Yetki/ErisimKurallari.cs — yetki kuralı tek yerde');
s.addNotes('Buğra: Yetki kuralı tek yerde: Core/Yetki/ErisimKurallari.cs. Başkasının kaydına 404 dönüyoruz ki kaydın var olup olmadığı bile anlaşılmasın. Şimdi sözü vatandaş ekranları için Süleyman\'a bırakıyorum.');

// =============== 6. 4 adımlı başvuru ===============
pres.addSection({ title: 'Süleyman — vatandaş ekranları' });
s = icerik('Süleyman — vatandaş ekranları');
s.addText('Vatandaş: 4 adımda başvuru', { placeholder: 'title' });
konusmaci(s, 'Süleyman', '4:00–7:00');
const adim = [
  ['Ne?', 'Kategori, başlık, açıklama'],
  ['Nerede?', 'Mahalle + harita (Leaflet, Batman sınırına kilitli) + adres'],
  ['Fotoğraf', 'En çok 3 adet; JPG, PNG, WebP; 5 MB'],
  ['Onay', 'Telefon + KVKK onayı + özet → takip numarası'],
];
const sr = KISI['Süleyman'].renk;
adim.forEach(([b, m], i) => {
  const x = 0.5 + i * 2.3;
  daire(s, x, 1.3, 0.55, i + 1, sr, 16);
  s.addText(b, { x: x + 0.65, y: 1.3, w: 1.45, h: 0.55, valign: 'middle', fontSize: 15, bold: true, color: sr, margin: 0, isTextBox: true });
  kart(s, x, 2.0, 2.1, 1.35, null, m, sr, { boyut: 13 });
});
kart(s, 0.5, 3.6, 4.4, 1.05, 'Doğrulama iki yerde', 'Tarayıcı hızlı uyarır; esas karar sunucuda verilir.', sr, { zemin: 'E7F2EB' });
kart(s, 5.1, 3.6, 4.4, 1.05, 'Çift tıklama', 'Gönder düğmesi kilitlenir; sunucu da 2 dk içindeki aynı başvuruyu ikinci kez kaydetmez.', sr, { zemin: 'E7F2EB' });
dosya(s, 0.5, 4.8, 9, 'Views/Basvuru/Olustur.cshtml · wwwroot/js/portal.js');
s.addNotes('Süleyman: Harita noktası metin olarak alınıyor; Türkçe ayarda 37.887 sayısı 37887 okunuyordu, bunu yakalayıp düzelttik. Dosyalar: Views/Basvuru/Olustur.cshtml, wwwroot/js/portal.js. Zaman kalırsa bu slayttan sonra 1 dakikalık canlı demo: form → takip numarası.');

// =============== 7. Takip ===============
s = icerik('Süleyman — vatandaş ekranları');
s.addText('Takip: girişsiz sorgu ve Başvurularım', { placeholder: 'title' });
konusmaci(s, 'Süleyman', '4:00–7:00');
kutu(s, 0.5, 1.3, 9.0, 0.6, 'Takip no  +  telefonun son 4 hanesi   →   yanlışsa tek tip mesaj: "Bilgiler eşleşmedi"', sr, { boyut: 14 });
s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 0.5, y: 2.15, w: 4.4, h: 2.05, rectRadius: 0.08, fill: { color: 'E7F2EB' }, line: { color: 'E7F2EB' }, objectName: 'Gösterilen' });
s.addText([
  { text: '✔  Gösterilen', options: { bold: true, fontSize: 15, color: K.iyi, breakLine: true } },
  { text: 'Durum', options: { bullet: true, breakLine: true } },
  { text: 'Tarihli zaman çizelgesi', options: { bullet: true, breakLine: true } },
  { text: 'Kategori ve başvuru tarihi', options: { bullet: true } },
], { x: 0.65, y: 2.25, w: 4.1, h: 1.85, valign: 'top', fontSize: 13, color: K.metin, margin: 0, paraSpaceAfter: 4, isTextBox: true });
s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 5.1, y: 2.15, w: 4.4, h: 2.05, rectRadius: 0.08, fill: { color: 'F6E6E6' }, line: { color: 'F6E6E6' }, objectName: 'Gizlenen' });
s.addText([
  { text: '✘  Gösterilmeyen (KVKK)', options: { bold: true, fontSize: 15, color: K.kotu, breakLine: true } },
  { text: 'Ad ve telefon', options: { bullet: true, breakLine: true } },
  { text: 'Açıklama ve fotoğraflar', options: { bullet: true, breakLine: true } },
  { text: 'Personel notu', options: { bullet: true } },
], { x: 5.25, y: 2.25, w: 4.1, h: 1.85, valign: 'top', fontSize: 13, color: K.metin, margin: 0, paraSpaceAfter: 4, isTextBox: true });
s.addText('Başvurularım: yalnız oturum sahibinin kayıtları · 375 px telefonda yatay kayma yok', { x: 0.5, y: 4.4, w: 9, h: 0.4, fontSize: 13, color: K.metin, margin: 0, isTextBox: true });
s.addNotes('Süleyman: Sorgu POST ile gidiyor ki telefon haneleri adres çubuğunda ve tarayıcı geçmişinde görünmesin. Yanlış bilgide hangi alanın yanlış olduğunu söylemiyoruz. Backend\'i Ahmet anlatacak.');

// =============== 8. Backend yolculuk ===============
pres.addSection({ title: 'Ahmet — backend' });
s = icerik('Ahmet — backend');
s.addText('Backend: bir başvurunun yolculuğu', { placeholder: 'title' });
konusmaci(s, 'Ahmet', '7:00–11:00');
const ar = KISI['Ahmet'].renk;
const satir1 = ['Form', 'CSRF', 'İstek sınırı', 'Vatandaş yetkisi', 'Doğrulama', 'Foto kontrolü'];
satir1.forEach((a, i) => {
  const x = 0.5 + i * 1.53;
  kutu(s, x, 1.3, 1.3, 0.6, a, ar, { dolgu: 'F7E8DE', yazi: K.metin, boyut: 12 });
  if (i < 5) ok(s, x + 1.32, 1.6, 0.19, 0, ar);
});
ok(s, 8.3, 1.92, 0, 0.35, ar);
kutu(s, 4.95, 2.3, 4.55, 0.85, 'BasvuruService: yeniden doğrular · transaction · takip no', ar, { boyut: 13 });
ok(s, 4.62, 2.725, 0.31, 0, ar, { flipH: true });
// ikinci sıra sağdan sola
['Takip no ekranı', 'Sistem: "Atandı"', 'Denetim: "Yeni"'].forEach((a, i) => {
  const x = 0.5 + i * 1.45;
  kutu(s, x, 2.3, 1.2, 0.85, a, ar, { dolgu: 'F7E8DE', yazi: K.metin, boyut: 12 });
});
ok(s, 1.72, 2.725, 0.21, 0, ar, { flipH: true });
ok(s, 3.17, 2.725, 0.21, 0, ar, { flipH: true });
kart(s, 0.5, 3.45, 4.4, 1.15, 'Sözleşme ve uygulama', 'IBasvuruService arayüzü · BasvuruService (EF Core)', ar, { boyut: 13 });
kart(s, 5.1, 3.45, 4.4, 1.15, 'Yarım iş kalmaz', 'Servis reddederse yüklenen fotoğraflar silinir.', ar, { boyut: 13 });
dosya(s, 0.5, 4.8, 9, 'Infrastructure/Services/BasvuruService.cs · Web/Controllers/BasvuruController.cs (Olustur)');
s.addNotes('Ahmet (7:00): Yukarıdaki sıra, bir başvuru gönderildiğinde sunucuda olanlar. Dosya Infrastructure/Services/BasvuruService.cs, controller tarafı BasvuruController.Olustur. Servis ekrana güvenmez, kendi de doğrular. Servis reddederse yüklenen fotoğraflar siliniyor, yarım iş kalmıyor.');

// =============== 9. Durum makinesi ===============
s = icerik('Ahmet — backend');
s.addText('Durum makinesi: kurallar sunucuda', { placeholder: 'title' });
konusmaci(s, 'Ahmet', '7:00–11:00');
const durumlar = ['Yeni', 'Atandı', 'İşlemde', 'Çözüldü', 'Kapatıldı'];
const dx = i => 0.5 + i * 1.9, DY = 1.85, DW = 1.4, DH = 0.6;
durumlar.forEach((d, i) => {
  kutu(s, dx(i), DY, DW, DH, d, i === 4 ? K.iyi : ar, { boyut: 14 });
  if (i < 4) ok(s, dx(i) + DW, DY + DH / 2, 0.5, 0, K.koyu);
});
// yönlendirme: Atandı→Atandı ve İşlemde→Atandı (üstte), itiraz: Çözüldü→İşlemde
const ust = DY - 0.35;
ok(s, dx(2) + 0.7, ust, 0, 0.35, K.gri, { okYok: true, flipV: true });
ok(s, dx(1) + 0.9, ust, dx(2) + 0.7 - (dx(1) + 0.9), 0, K.gri, { okYok: true });
ok(s, dx(1) + 0.9, ust, 0, 0.35, K.gri);
s.addText('yönlendirme (gerekçeli)', { x: dx(1) + 0.9, y: ust - 0.3, w: 2.0, h: 0.28, fontSize: 11, italic: true, color: K.gri, margin: 0, isTextBox: true });
ok(s, dx(3) + 0.7, ust, 0, 0.35, K.gri, { okYok: true, flipV: true });
ok(s, dx(2) + 1.1, ust, dx(3) + 0.7 - (dx(2) + 1.1), 0, K.gri, { okYok: true, flipH: false });
ok(s, dx(2) + 1.1, ust, 0, 0.35, K.gri);
s.addText('itiraz', { x: dx(3) - 0.05, y: ust - 0.3, w: 1.0, h: 0.28, fontSize: 11, italic: true, color: K.gri, margin: 0, isTextBox: true });
// ret
kutu(s, dx(1) + 0.95, 2.95, 1.4, 0.55, 'Reddedildi', K.kotu, { boyut: 13 });
[0, 1, 2].forEach(i => ok(s, dx(i) + 0.7, DY + DH, 0, 0.5, K.kotu, { okYok: true }));
ok(s, dx(0) + 0.7, DY + DH + 0.5, dx(2) + 0.7 - (dx(0) + 0.7), 0, K.kotu, { okYok: true });
s.addText('gerekçeli ret', { x: dx(2) + 0.85, y: 2.85, w: 1.6, h: 0.28, fontSize: 11, italic: true, color: K.kotu, margin: 0, isTextBox: true });
kart(s, 0.5, 3.75, 4.4, 0.95, 'Rol kuralı', 'İlk atama Sistem/Yönetici · işleme alma ve çözme personel · kapatma vatandaş/sistem/yönetici', ar, { boyut: 12 });
kart(s, 5.1, 3.75, 4.4, 0.95, 'Gerekçe zorunlu', 'Yönlendirme, ret, itiraz ve çözümde not girilmeden geçiş olmaz.', ar, { boyut: 12 });
dosya(s, 0.5, 4.8, 9, 'Core/Enums/BasvuruGecisKurallari.cs — tek switch');
s.addNotes('Ahmet: Geçiş tablosu tek bir switch ifadesi; tabloda olmayan geçiş sunucuda reddedilir. Ekranda düğmeyi gizlemek yetmez, biri isteği elle gönderebilir. Personel ekranındaki seçenekler de aynı fonksiyonla süzülüyor. Dosya: Core/Enums/BasvuruGecisKurallari.cs.');

// =============== 10. Takip no ===============
s = icerik('Ahmet — backend');
s.addText('Takip numarası, transaction ve geçmiş', { placeholder: 'title' });
konusmaci(s, 'Ahmet', '7:00–11:00');
const tn = [['BLD', 'önek'], ['2026', 'yıl'], ['000123', 'veritabanı Id'], ['3', 'Id % 10']];
let tx = 1.2;
tn.forEach(([p, a], i) => {
  const w = [1.1, 1.3, 2.1, 0.7][i];
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: tx, y: 1.3, w, h: 0.8, rectRadius: 0.06, fill: { color: i === 2 ? ar : 'F7E8DE' }, line: { color: ar }, objectName: 'Takip parçası ' + p });
  s.addText(p, { x: tx, y: 1.3, w, h: 0.8, align: 'center', valign: 'middle', fontFace: 'Consolas', fontSize: 26, bold: true, color: i === 2 ? K.beyaz : K.metin, margin: 0, isTextBox: true });
  s.addText(a, { x: tx, y: 2.15, w, h: 0.3, align: 'center', fontSize: 11, color: K.gri, margin: 0, isTextBox: true });
  tx += w + 0.35;
  if (i < 3) s.addText('–', { x: tx - 0.35, y: 1.3, w: 0.35, h: 0.8, align: 'center', valign: 'middle', fontSize: 26, color: K.gri, margin: 0, isTextBox: true });
});
['Geçici numarayla kaydet', 'Id’yi al', 'Gerçek numarayı yaz'].forEach((a, i) => {
  const x = 0.5 + i * 2.0;
  kutu(s, x, 2.85, 1.7, 0.6, a, ar, { boyut: 12 });
  if (i < 2) ok(s, x + 1.72, 3.15, 0.26, 0, ar);
});
s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 0.4, y: 2.7, w: 5.8, h: 0.9, rectRadius: 0.08, fill: { type: 'none' }, line: { color: ar, width: 1.25, dashType: 'dash' }, objectName: 'Transaction çerçevesi' });
s.addText('tek transaction', { x: 0.5, y: 3.62, w: 3, h: 0.28, fontSize: 11, italic: true, color: ar, margin: 0, isTextBox: true });
kart(s, 6.5, 2.7, 3.0, 2.0, 'Durum geçmişi', 'DenetimKayitlari tablosundan: kim, ne zaman, eski → yeni durum, not', ar, { boyut: 12 });
kart(s, 0.5, 4.0, 5.7, 0.7, null, 'Sahiplik: oturumdaki kullanıcı Id’si (incelemede T.C.’den düzeltildi)', ar, { boyut: 12, valign: 'middle' });
s.addNotes('Ahmet: Takip numarası veritabanı Id\'sinden üretiliyor; Id kayıttan sonra belli olduğu için önce geçici numarayla kaydediyoruz, sonra gerçek numarayı yazıyoruz. İkisi tek transaction içinde; arada hata olursa yarım kayıt kalmıyor. Veritabanını Yusuf anlatacak.');

// =============== 11. Veritabanı ===============
pres.addSection({ title: 'Yusuf — veri ve personel' });
s = icerik('Yusuf — veri ve personel');
s.addText('Veritabanı: SQL Server, EF Core Code First', { placeholder: 'title' });
konusmaci(s, 'Yusuf', '11:00–15:00');
const yr = KISI['Yusuf'].renk;
const tablolar = [
  ['AspNetUsers', 'Identity + AdSoyad, BirimId, PasifMi', 0.5, 1.3],
  ['Birimler', '5 müdürlük, başlangıç verisiyle', 0.5, 2.85],
  ['Basvurular', 'TakipNo benzersiz indeks · Durum eşzamanlılık belirteci · Konum', 3.75, 1.3],
  ['DenetimKayitlari', 'Kim, ne zaman, eski → yeni, not', 3.75, 2.85],
];
tablolar.forEach(([ad, alan, x, y]) => {
  s.addShape(pres.shapes.RECTANGLE, { x, y, w: 2.9, h: 0.4, fill: { color: yr }, line: { color: yr }, objectName: 'Tablo başlığı ' + ad });
  s.addText(ad, { x: x + 0.1, y, w: 2.7, h: 0.4, valign: 'middle', fontFace: 'Consolas', fontSize: 13, bold: true, color: K.beyaz, margin: 0, isTextBox: true });
  s.addShape(pres.shapes.RECTANGLE, { x, y: y + 0.4, w: 2.9, h: 0.85, fill: { color: 'F0ECF6' }, line: { color: yr }, objectName: 'Tablo gövdesi ' + ad });
  s.addText(alan, { x: x + 0.1, y: y + 0.45, w: 2.7, h: 0.75, valign: 'top', fontSize: 12, color: K.metin, margin: 0, isTextBox: true });
});
ok(s, 3.4, 1.92, 0.35, 0, yr, { okYok: true });
ok(s, 1.95, 2.55, 0, 0.3, yr, { okYok: true });
ok(s, 5.2, 2.55, 0, 0.3, yr, { okYok: true });
s.addText('5', { x: 7.1, y: 1.2, w: 2.4, h: 1.0, align: 'center', fontFace: 'Cambria', fontSize: 60, bold: true, color: yr, margin: 0, isTextBox: true });
s.addText('migration, sırayla', { x: 7.1, y: 2.2, w: 2.4, h: 0.3, align: 'center', fontSize: 12, color: K.gri, margin: 0, isTextBox: true });
kart(s, 7.0, 2.7, 2.5, 1.45, 'Bilinçli ödün', 'Mahalle ve birim şimdilik Konum sütununda kodlu; %100’de ayrı sütun.', yr, { boyut: 12, zemin: 'F0ECF6' });
s.addText('Alan uzunlukları gerçek SQL Server’da test ediliyor', { x: 0.5, y: 4.4, w: 6.2, h: 0.35, fontSize: 13, italic: true, color: K.gri, margin: 0, isTextBox: true });
s.addNotes('Yusuf (11:00): SQL Server, EF Core Code First, 5 migration. SQLite testleri sütun uzunluğunu denetlemiyor; 500 karakterlik adres SQL Server\'da kaydı çökertiyordu, gerçek SQL Server testiyle yakaladık. Mahalle ve birim şimdilik Konum sütununda kodlu, bu bilinçli bir ödün; %100\'de ayrı sütun olacak.');

// =============== 12. Fotoğraf deposu ===============
s = icerik('Yusuf — veri ve personel');
s.addText('Güvenli fotoğraf deposu', { placeholder: 'title' });
konusmaci(s, 'Yusuf', '11:00–15:00');
const foto = [
  ['İmza kontrolü', 'Adı .png olan betik reddedilir; 5 MB, en çok 3'],
  ['Rastgele ad', 'GUID ad verilir, wwwroot dışında saklanır'],
  ['Önce yetki', 'Görmek için yetki kontrolü, sonra akış; önbelleğe alınmaz'],
  ['Yol koruması', '../ ile klasör dışına çıkma engelli'],
];
foto.forEach(([b, m], i) => {
  const x = 0.5 + i * 2.3;
  daire(s, x + 0.65, 1.3, 0.75, i + 1, yr, 20);
  if (i < 3) ok(s, x + 1.45, 1.675, 1.5, 0, yr);
  kart(s, x, 2.25, 2.1, 1.55, b, m, yr, { boyut: 13, zemin: 'F0ECF6' });
});
s.addText('İstemci dosya yolunu hiç görmez; yalnız fotoğrafın sıra numarasını gönderir.', { x: 0.5, y: 4.05, w: 9, h: 0.4, fontSize: 14, italic: true, color: K.metin, margin: 0, isTextBox: true });
dosya(s, 0.5, 4.6, 9, 'Infrastructure/Services/DosyaDepolamaServisi.cs');
s.addNotes('Yusuf: Dosya: Infrastructure/Services/DosyaDepolamaServisi.cs. Uzantıya değil dosyanın ilk baytlarına bakıyoruz. Dosya wwwroot dışında olduğu için doğrudan adresle açılamaz; her istek yetki kontrolünden geçer. İstemci dosya yolunu hiç görmüyor, yalnız sıra numarası gönderiyor.');

// =============== 13. Personel + eşzamanlılık ===============
s = icerik('Yusuf — veri ve personel');
s.addText('Personel paneli: iki kişi aynı anda işlerse', { placeholder: 'title' });
konusmaci(s, 'Yusuf', '11:00–15:00');
s.addText('Personel A', { x: 0.5, y: 1.45, w: 1.3, h: 0.6, valign: 'middle', fontSize: 14, bold: true, color: yr, margin: 0, isTextBox: true });
s.addText('Personel B', { x: 0.5, y: 2.35, w: 1.3, h: 0.6, valign: 'middle', fontSize: 14, bold: true, color: yr, margin: 0, isTextBox: true });
['1. Açar', '2. Kaydeder', '3. Kaydeder'].forEach((t, i) => s.addText(t, { x: 1.9 + i * 2.55, y: 1.1, w: 2.4, h: 0.3, align: 'center', fontSize: 12, bold: true, color: K.gri, margin: 0, isTextBox: true }));
kutu(s, 1.9, 1.45, 2.4, 0.6, 'görür: Atandı', yr, { dolgu: 'F0ECF6', yazi: K.metin, boyut: 12 });
kutu(s, 1.9, 2.35, 2.4, 0.6, 'görür: Atandı', yr, { dolgu: 'F0ECF6', yazi: K.metin, boyut: 12 });
kutu(s, 4.45, 1.45, 2.4, 0.6, '→ İşlemde  ✔', K.iyi, { boyut: 13 });
kutu(s, 7.0, 2.35, 2.5, 0.6, '→ Reddedildi  ✘', K.kotu, { boyut: 13 });
s.addText('"Siz incelerken başka biri güncelledi; sayfayı yenileyin"', { x: 7.0, y: 3.0, w: 2.5, h: 0.6, fontSize: 11, italic: true, color: K.kotu, margin: 0, isTextBox: true });
kart(s, 0.5, 3.75, 4.4, 1.0, 'Katman 1: görülen durum', 'Form ekranda gösterilen durumu da gönderir; farklıysa servis reddeder.', yr, { boyut: 12, zemin: 'F0ECF6' });
kart(s, 5.1, 3.75, 4.4, 1.0, 'Katman 2: eşzamanlılık belirteci', 'UPDATE … WHERE Durum = @eski; araya giren yazma sessizce ezilmez.', yr, { boyut: 12, zemin: 'F0ECF6' });
s.addNotes('Yusuf: Personel yalnız kendi birimini görür, başka birime 403. Detay, fotoğraf ve geçmiş tek pencerede; yalnız geçerli sonraki durumlar listelenir. Önlem olmasa ikinci personelin "Reddedildi"si ilkinin "İşlemde"sini sessizce ezerdi. İki katman var: görülen durum kontrolü ve Durum sütununun eşzamanlılık belirteci olması. İstatistik ve testleri Serhat anlatacak.');

// =============== 14. G1–G5 ===============
pres.addSection({ title: 'Serhat — yönetim ve test' });
s = icerik('Serhat — yönetim ve test');
s.addText('Yönetim paneli: G1–G5 göstergeleri', { placeholder: 'title' });
konusmaci(s, 'Serhat', '15:00–19:00');
const zr = KISI['Serhat'].renk;
const g = [['G1', 'Açık başvuru'], ['G2', 'Bugünkü başvuru'], ['G3', 'Durum dağılımı'], ['G4', 'Kategori dağılımı'], ['G5', 'Son 7 gün']];
g.forEach(([k, a], i) => {
  const x = 0.5 + i * 1.84;
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y: 1.3, w: 1.68, h: 1.5, rectRadius: 0.08, fill: { color: 'F7E6EB' }, line: { color: 'F7E6EB' }, objectName: 'Gösterge ' + k });
  s.addText(k, { x, y: 1.4, w: 1.68, h: 0.75, align: 'center', fontFace: 'Cambria', fontSize: 34, bold: true, color: zr, margin: 0, isTextBox: true });
  s.addText(a, { x, y: 2.15, w: 1.68, h: 0.5, align: 'center', fontSize: 13, color: K.metin, margin: 0, isTextBox: true });
});
kart(s, 0.5, 3.05, 2.9, 1.4, 'Gerçek veri', 'Başvurular tablosundan hesaplanır, örnek veri değil.', zr, { boyut: 12 });
kart(s, 3.55, 3.05, 2.9, 1.4, 'Türkiye saati', 'Gün sınırı UTC değil yerel saate göre.', zr, { boyut: 12 });
kart(s, 6.6, 3.05, 2.9, 1.4, 'Chart.js', 'Halka, çubuk ve çizgi grafik; yalnız Yönetici rolü görür.', zr, { boyut: 12 });
dosya(s, 0.5, 4.7, 9, 'Infrastructure/Services/IstatistikServisi.cs');
s.addNotes('Serhat (15:00): Dosya Infrastructure/Services/IstatistikServisi.cs. Göstergeler gerçek başvurulardan hesaplanıyor. Saat dilimini çevirmeseydik gece 3\'e kadarki başvurular önceki güne sayılırdı.');

// =============== 15. Test ===============
s = icerik('Serhat — yönetim ve test');
s.addText('Test: 178 / 178 geçti', { placeholder: 'title' });
konusmaci(s, 'Serhat', '15:00–19:00');
s.addText('178', { x: 0.5, y: 1.2, w: 3.2, h: 1.2, fontFace: 'Cambria', fontSize: 72, bold: true, color: zr, margin: 0, isTextBox: true });
s.addText('otomatik test · 0 kalan · 0 atlanan', { x: 0.5, y: 2.4, w: 3.4, h: 0.35, fontSize: 13, color: K.gri, margin: 0, isTextBox: true });
s.addText([
  { text: 'Her PR’da GitHub Actions: derleme, eksik migration kontrolü, SQL Server 2022 ile testler, Docker kurulumu', options: { bullet: true, breakLine: true } },
  { text: 'Elle uçtan uca: başvuru → yeniden başlatma → kayıt duruyor → personel işledi → sorguda güncel', options: { bullet: true } },
], { x: 0.5, y: 2.95, w: 4.2, h: 1.7, fontSize: 13, color: K.metin, margin: 0, paraSpaceAfter: 6, valign: 'top', isTextBox: true });
s.addChart(pres.charts.BAR, [{ name: 'Test sayısı', labels: ['Birim', 'Entegrasyon', 'Güvenlik', 'Smoke', 'Veritabanı'], values: [99, 69, 6, 2, 2] }], {
  x: 5.0, y: 1.15, w: 4.5, h: 3.6, barDir: 'bar', chartColors: [zr],
  showTitle: true, title: 'Türe göre test sayısı', titleFontSize: 13, titleColor: K.metin, titleFontFace: '+mn-lt',
  showValue: true, dataLabelPosition: 'outEnd', dataLabelFontSize: 11, dataLabelColor: K.metin, dataLabelFontFace: '+mn-lt',
  catAxisLabelColor: K.metin, catAxisLabelFontSize: 11, catAxisLabelFontFace: '+mn-lt', catAxisOrientation: 'maxMin',
  valAxisHidden: true, valGridLine: { style: 'none' }, catGridLine: { style: 'none' }, showLegend: false, barGapWidthPct: 60,
});
s.addNotes('Serhat: 178 testin 99\'u birim, 69\'u entegrasyon testi; entegrasyon testlerinde uygulama bellekte gerçek HTTP ile çalışıyor. Bazı testler gerçek SQL Server\'da koşuyor. CSRF\'siz istek 400, başka birimin fotoğrafı engelli, eşzamanlı güncelleme reddediliyor — hepsi testli.');

// =============== 16. Hatalar ===============
s = icerik('Serhat — yönetim ve test');
s.addText('İncelemede yakalanan hatalar', { placeholder: 'title' });
konusmaci(s, 'Serhat', '15:00–19:00');
const hatalar = [
  ['SQL Server’da adres taşması', 'Uzunluk sınırı + gerçek SQL Server testi'],
  ['Hata anında yarım kayıt', 'Kayıt ve takip no tek transaction'],
  ['Başvurularım boş geliyordu (T.C. ile sahiplik)', 'Oturumdaki kullanıcı Id’si'],
  ['Girişsiz sorguda personel notu görünüyordu', 'Not sorgu sonucundan çıkarıldı'],
  ['İki personel birbirini eziyordu', 'İyimser kilitleme, iki katman'],
];
s.addText('Hata', { x: 0.5, y: 1.15, w: 4.3, h: 0.3, fontSize: 12, bold: true, color: K.kotu, margin: 0, isTextBox: true });
s.addText('Çözüm', { x: 5.2, y: 1.15, w: 4.3, h: 0.3, fontSize: 12, bold: true, color: K.iyi, margin: 0, isTextBox: true });
hatalar.forEach(([h, c], i) => {
  const y = 1.5 + i * 0.64;
  kutu(s, 0.5, y, 4.3, 0.52, h, 'F6E6E6', { yazi: K.metin, kalin: false, boyut: 13 });
  ok(s, 4.85, y + 0.26, 0.3, 0, K.gri);
  kutu(s, 5.2, y, 4.3, 0.52, c, 'E7F2EB', { yazi: K.metin, kalin: false, boyut: 13 });
});
s.addNotes('Serhat: Kod incelemesi ve testler sayesinde bunları teslimden önce bulduk. Her birinin artık bir testi var.');

// =============== 17. %60 / %100 ===============
s = icerik('Serhat — yönetim ve test');
s.addText('%60 tamam, %100 için plan', { placeholder: 'title' });
konusmaci(s, 'Serhat', '15:00–19:00');
s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 0.5, y: 1.25, w: 4.4, h: 3.5, rectRadius: 0.08, fill: { color: 'E7F2EB' }, line: { color: 'E7F2EB' }, objectName: 'Tamam' });
s.addText([
  { text: '✔  Bugün çalışıyor', options: { bold: true, fontSize: 15, color: K.iyi, breakLine: true } },
  ...['Kimlik ve roller', 'Kalıcı başvuru (harita + fotoğraf)', 'Otomatik atama, personel paneli', 'Durum makinesi ve denetim izi', 'Eşzamanlılık koruması', 'Sorgu, Başvurularım, G1–G5', 'Docker + CI, 178 test']
    .map((t, i, a) => ({ text: t, options: { bullet: true, breakLine: i < a.length - 1 } })),
], { x: 0.65, y: 1.35, w: 4.1, h: 3.3, valign: 'top', fontSize: 15, color: K.metin, margin: 0, paraSpaceAfter: 7, isTextBox: true });
s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 5.1, y: 1.25, w: 4.4, h: 3.5, rectRadius: 0.08, fill: { color: 'FBF1DE' }, line: { color: 'FBF1DE' }, objectName: 'Plan' });
s.addText([
  { text: '→  21 Aralık’a kadar', options: { bold: true, fontSize: 15, color: 'A86F12', breakLine: true } },
  ...['SignalR ile anlık bildirim', 'Başka birime yönlendirme ekranı', 'İş yüküne göre personel ataması', 'Telefon maskeleme', 'G6–G9 göstergeleri', 'Gerçek kullanıcı kabul testi', 'Kullanım kılavuzları']
    .map((t, i, a) => ({ text: t, options: { bullet: true, breakLine: i < a.length - 1 } })),
], { x: 5.25, y: 1.35, w: 4.1, h: 3.3, valign: 'top', fontSize: 15, color: K.metin, margin: 0, paraSpaceAfter: 7, isTextBox: true });
s.addNotes('Serhat: Eksiklerimizi biliyoruz ve sahipleri belli. Sözü kapanış için Buğra\'ya bırakıyorum.');

// =============== 18. Kapanış ===============
pres.addSection({ title: 'Buğra — kapanış' });
s = pres.addSlide({ masterName: 'KOYU', sectionTitle: 'Buğra — kapanış' });
s.addText('Teşekkürler', { x: 0.6, y: 1.2, w: 8.8, h: 0.9, fontFace: 'Cambria', fontSize: 44, bold: true, color: K.beyaz, margin: 0, isTextBox: true });
s.addText('Sorularınız?', { x: 0.6, y: 2.1, w: 8.8, h: 0.5, fontSize: 22, color: K.vurgu, margin: 0, isTextBox: true });
s.addText([
  { text: 'Depo: ', options: { color: '9FBFCB' } }, { text: 'github.com/zhao12yan/BelediyeBasvuru', options: { color: K.beyaz, breakLine: true } },
  { text: 'Kurulum: ', options: { color: '9FBFCB' } }, { text: 'docker compose up --build', options: { color: K.beyaz, fontFace: 'Consolas' } },
], { x: 0.6, y: 3.0, w: 8.8, h: 0.8, fontSize: 14, margin: 0, paraSpaceAfter: 4, isTextBox: true });
ekip.forEach(([ad, k], i) => {
  const x = 0.6 + i * 1.78;
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y: 4.3, w: 1.62, h: 0.5, rectRadius: 0.25, fill: { color: KISI[k].renk }, line: { color: KISI[k].renk }, objectName: 'Ekip ' + ad });
  s.addText(ad, { x, y: 4.3, w: 1.62, h: 0.5, align: 'center', valign: 'middle', fontSize: 11, bold: true, color: K.beyaz, margin: 0, isTextBox: true });
});
s.addNotes('Buğra (19:00): Sorulara her ekip üyesi kendi bölümü için cevap verecek. Backend sorularını Ahmet, veritabanı ve dosya sorularını Yusuf, ekran sorularını Süleyman, istatistik ve test sorularını Serhat, mimari ve süreç sorularını Buğra cevaplar.');

(async () => {
  await pres.writeFile({ fileName: CIKTI });
  await applyTheme(CIKTI, THEME);
  console.log('yazıldı', CIKTI);
})();
