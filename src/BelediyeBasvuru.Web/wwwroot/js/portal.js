// K2 (Süleyman Aydoğdu) vatandaş portalı etkileşimleri — Views/Basvuru/*.cshtml.
// Sayfa form gönderimini yine sunucu yapar (Razor + controller); bu dosya yalnız kullanım kolaylığı sağlar:
// adım adım form, karakter sayaçları, fotoğraf sürükle-bırak + önizleme, özet ve personel işlem penceresi.
// Güvenlik: kullanıcı verisi DOM'a yalnız textContent ile yazılır (innerHTML yok).
(function () {
    'use strict';

    const IZINLI_TURLER = ['image/jpeg', 'image/png', 'image/webp'];
    const EN_FAZLA_FOTO = 3;
    const EN_BUYUK_BOYUT = 5 * 1024 * 1024;

    document.addEventListener('DOMContentLoaded', function () {
        basvuruFormunuKur();
        sorguFormunuKur();
        personelPenceresiniKur();
    });

    // ===== 4 adımlı başvuru formu =====
    function basvuruFormunuKur() {
        const form = document.getElementById('basvuruForm');
        if (!form) return;

        let mevcutAdim = 1;
        let fotograflar = [];

        const el = (id) => document.getElementById(id);
        const kategori = el('KategoriId');
        const baslik = el('Baslik');
        const aciklama = el('Aciklama');
        const mahalle = el('MahalleId');
        const telefon = el('Telefon');
        const kvkk = el('KvkkOnayi');
        const dosyaGirdisi = el('Fotograflar');

        // Karakter sayaçları
        sayacBagla(baslik, el('baslik-char-count'), 120);
        sayacBagla(aciklama, el('aciklama-char-count'), 2000);

        // Adım düğmeleri (data-adim="N")
        form.querySelectorAll('[data-adim]').forEach(function (dugme) {
            dugme.addEventListener('click', function () {
                adimaGit(parseInt(dugme.dataset.adim, 10));
            });
        });

        const harita = haritayiKur(el('konum-haritasi'), el('Enlem'), el('Boylam'), el('secili-konum'));

        mahalle.addEventListener('change', function () { mahalleDegisti(true); });
        if (mahalle.value) mahalleDegisti(false);

        // Fotoğraf alanı
        const birakmaAlani = el('dropzone');
        birakmaAlani.addEventListener('click', function () { dosyaGirdisi.click(); });
        birakmaAlani.addEventListener('keydown', function (e) {
            if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); dosyaGirdisi.click(); }
        });
        ['dragenter', 'dragover'].forEach(function (olay) {
            birakmaAlani.addEventListener(olay, function (e) { e.preventDefault(); birakmaAlani.classList.add('dragover'); });
        });
        ['dragleave', 'drop'].forEach(function (olay) {
            birakmaAlani.addEventListener(olay, function (e) { e.preventDefault(); birakmaAlani.classList.remove('dragover'); });
        });
        birakmaAlani.addEventListener('drop', function (e) { dosyalariEkle(e.dataTransfer.files); });
        dosyaGirdisi.addEventListener('change', function () { dosyalariEkle(dosyaGirdisi.files); });

        // Gönderim: KVKK kutusu işaretli değilse durdur; çift tıklamayı engelle.
        form.addEventListener('submit', function (e) {
            if (!adimGecerliMi(1) || !adimGecerliMi(2)) {
                e.preventDefault();
                adimaGit(!adimGecerliMi(1) ? 1 : 2, true);
                return;
            }
            if (!kvkk.checked) {
                e.preventDefault();
                kvkk.classList.add('is-invalid');
                return;
            }
            kvkk.classList.remove('is-invalid');
            const gonder = el('gonder-dugmesi');
            gonder.disabled = true;
            gonder.textContent = 'Gönderiliyor…';
        });

        // JS açık: dosya girdisini gizle (bırakma alanı kullanılır) ve yalnız bir adımı göster.
        // Sunucu hata döndürdüyse ilk hatalı alanın bulunduğu adım açılır.
        dosyaGirdisi.classList.add('d-none');
        const ilkHata = form.querySelector('.input-validation-error, .field-validation-error');
        const hataAdimi = ilkHata && ilkHata.closest('.wizard-step-content');
        adimaGit(hataAdimi ? parseInt(hataAdimi.dataset.step, 10) : 1, true, !hataAdimi);

        function adimaGit(hedef, dogrulamaYok, kaydirmaYok) {
            if (!dogrulamaYok && hedef > mevcutAdim) {
                for (let a = mevcutAdim; a < hedef; a++) {
                    if (!adimGecerliMi(a, true)) return;
                }
            }

            for (let a = 1; a <= 4; a++) {
                el('step-content-' + a).classList.toggle('d-none', a !== hedef);
                const gosterge = el('step-indicator-' + a);
                gosterge.classList.toggle('active', a === hedef);
                gosterge.classList.toggle('completed', a < hedef);
                if (a === hedef) gosterge.setAttribute('aria-current', 'step'); else gosterge.removeAttribute('aria-current');
            }
            mevcutAdim = hedef;
            el('wizard-progress').style.width = ((hedef - 1) / 3 * 100) + '%';
            if (hedef === 2 && harita) harita.boyutla();
            if (hedef === 4) ozetiGuncelle();
            if (!kaydirmaYok) el('basvuru-kart').scrollIntoView({ behavior: 'smooth', block: 'start' });
        }

        function adimGecerliMi(adim, isaretle) {
            const kontroller = adim === 1
                ? [[kategori, !!kategori.value],
                   [baslik, baslik.value.trim().length >= 5 && baslik.value.length <= 120],
                   [aciklama, aciklama.value.trim().length >= 20 && aciklama.value.length <= 2000]]
                : adim === 2
                    ? [[mahalle, !!mahalle.value],
                       [telefon, /^05\d{9}$/.test(telefon.value.trim())]]
                    : [];
            let gecerli = true;
            kontroller.forEach(function (k) {
                if (isaretle) k[0].classList.toggle('is-invalid', !k[1]);
                if (!k[1]) gecerli = false;
            });
            return gecerli;
        }

        // kullaniciSecti: mahalle elle değişti → önceki harita noktası silinir, işaret mahalle merkezine gider.
        // Sayfa sunucudan hata ile döndüyse (kullaniciSecti=false) seçilmiş nokta korunur.
        function mahalleDegisti(kullaniciSecti) {
            const secili = mahalle.options[mahalle.selectedIndex];
            if (!secili || !secili.value) return;
            el('info-bolge-ekibi').textContent = secili.text.split(' - ')[0].trim() + ' Ekipleri';
            if (harita) harita.mahalleyeGit(parseFloat(secili.dataset.lat), parseFloat(secili.dataset.lng), kullaniciSecti);
        }

        function dosyalariEkle(liste) {
            const uyarilar = [];
            Array.from(liste).forEach(function (dosya) {
                if (fotograflar.length >= EN_FAZLA_FOTO) {
                    uyarilar.push('En fazla 3 adet fotoğraf yükleyebilirsiniz.');
                } else if (!IZINLI_TURLER.includes(dosya.type)) {
                    uyarilar.push(dosya.name + ': yalnız JPG, PNG veya WebP yüklenebilir.');
                } else if (dosya.size > EN_BUYUK_BOYUT) {
                    uyarilar.push(dosya.name + ": 5 MB'dan büyük.");
                } else {
                    fotograflar.push(dosya);
                }
            });
            const uyari = el('foto-uyari');
            uyari.textContent = Array.from(new Set(uyarilar)).join(' ');
            uyari.classList.toggle('d-none', uyarilar.length === 0);
            girdiyiEsitle();
            onizlemeleriCiz();
        }

        // Sürükle-bırakılan dosyalar da forma gitsin: <input type=file>'ın listesini seçili dosyalarla değiştir.
        function girdiyiEsitle() {
            const aktarim = new DataTransfer();
            fotograflar.forEach(function (f) { aktarim.items.add(f); });
            dosyaGirdisi.files = aktarim.files;
        }

        function onizlemeleriCiz() {
            const izgara = el('photo-preview-grid');
            el('photo-count').textContent = fotograflar.length;
            izgara.querySelectorAll('img').forEach(function (img) { URL.revokeObjectURL(img.src); });
            izgara.replaceChildren();

            if (fotograflar.length === 0) {
                const bos = document.createElement('div');
                bos.className = 'col-12 text-muted small text-center py-3 bg-light rounded border';
                bos.textContent = 'Henüz fotoğraf eklenmedi. (İsteğe bağlı)';
                izgara.appendChild(bos);
                return;
            }

            fotograflar.forEach(function (dosya, sira) {
                const sutun = document.createElement('div');
                sutun.className = 'col-4 col-md-3';
                const kart = document.createElement('div');
                kart.className = 'image-preview-card';
                const img = document.createElement('img');
                img.src = URL.createObjectURL(dosya);
                img.alt = dosya.name;
                const sil = document.createElement('button');
                sil.type = 'button';
                sil.className = 'remove-btn';
                sil.setAttribute('aria-label', dosya.name + ' fotoğrafını kaldır');
                sil.textContent = '×';
                sil.addEventListener('click', function () {
                    fotograflar.splice(sira, 1);
                    girdiyiEsitle();
                    onizlemeleriCiz();
                });
                kart.append(img, sil);
                sutun.appendChild(kart);
                izgara.appendChild(sutun);
            });
        }

        function ozetiGuncelle() {
            const seciliMetin = (s) => (s.value && s.options[s.selectedIndex]) ? s.options[s.selectedIndex].text : '-';
            const adres = el('AdresTarifi').value.trim();
            el('summary-kategori').textContent = seciliMetin(kategori);
            el('summary-mahalle').textContent = seciliMetin(mahalle) + (adres ? ' / ' + adres : '');
            el('summary-baslik').textContent = baslik.value.trim() || '-';
            el('summary-aciklama').textContent = aciklama.value.trim() || '-';
            el('summary-telefon').textContent = telefon.value.trim() || '-';
            el('summary-photo-count').textContent = fotograflar.length + ' Adet Fotoğraf';
        }
    }

    // ===== Konum haritası (Leaflet, #22) =====
    // Harita Batman sınır kutusuyla sınırlıdır; seçilen nokta gizli Enlem/Boylam alanlarına "." ondalıkla yazılır.
    // Leaflet yüklenemezse (CDN erişilemez) harita gizli kalır, form mahalle merkeziyle çalışır.
    function haritayiKur(kutu, enlemGirdisi, boylamGirdisi, bilgi) {
        if (!kutu || !window.L) return null;

        const sinir = window.L.latLngBounds(
            [parseFloat(kutu.dataset.guney), parseFloat(kutu.dataset.bati)],
            [parseFloat(kutu.dataset.kuzey), parseFloat(kutu.dataset.dogu)]);
        const icindeMi = (ll) => sinir.contains(ll);

        kutu.classList.remove('d-none');
        const harita = window.L.map(kutu, { maxBounds: sinir.pad(0.05), maxBoundsViscosity: 1.0, minZoom: 9 })
            .setView([37.8812, 41.1351], 12);
        window.L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
            maxZoom: 19,
            attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> katkıcıları'
        }).addTo(harita);

        const isaret = window.L.marker(harita.getCenter(), { draggable: true, keyboard: true, title: 'Başvuru konumu' });

        function noktaYaz(ll) {
            if (!icindeMi(ll)) {
                bilgi.textContent = 'Seçilen nokta Batman il sınırları dışında; lütfen Batman içinde bir nokta seçin.';
                return;
            }
            isaret.setLatLng(ll).addTo(harita);
            enlemGirdisi.value = ll.lat.toFixed(6);
            boylamGirdisi.value = ll.lng.toFixed(6);
            bilgi.textContent = 'Seçilen nokta: ' + enlemGirdisi.value + ', ' + boylamGirdisi.value;
        }

        harita.on('click', function (e) { noktaYaz(e.latlng); });
        isaret.on('dragend', function () { noktaYaz(isaret.getLatLng()); });

        // Sunucu formu hatayla geri döndürdüyse önceki nokta yeniden gösterilir.
        if (enlemGirdisi.value && boylamGirdisi.value) {
            const onceki = window.L.latLng(parseFloat(enlemGirdisi.value), parseFloat(boylamGirdisi.value));
            if (icindeMi(onceki)) { noktaYaz(onceki); harita.setView(onceki, 15); }
        }

        return {
            boyutla: function () { setTimeout(function () { harita.invalidateSize(); }, 0); },
            mahalleyeGit: function (enlem, boylam, noktayiSil) {
                if (isNaN(enlem) || isNaN(boylam)) return;
                if (noktayiSil || !enlemGirdisi.value) {
                    enlemGirdisi.value = '';
                    boylamGirdisi.value = '';
                    bilgi.textContent = 'Mahalle merkezi kullanılacak. Tam yeri işaretlemek için haritaya tıklayın.';
                    isaret.setLatLng([enlem, boylam]).addTo(harita);
                    harita.setView([enlem, boylam], 14);
                }
            }
        };
    }

    function sayacBagla(girdi, sayac, sinir) {
        if (!girdi || !sayac) return;
        const yaz = function () { sayac.textContent = girdi.value.length + '/' + sinir; };
        girdi.addEventListener('input', yaz);
        yaz();
    }

    // ===== Takip sorgusu =====
    function sorguFormunuKur() {
        const takipNo = document.getElementById('TakipNo');
        if (!takipNo) return;
        takipNo.addEventListener('input', function () {
            const imlec = takipNo.selectionStart;
            takipNo.value = takipNo.value.toLocaleUpperCase('en-US');
            takipNo.setSelectionRange(imlec, imlec);
        });
    }

    // ===== Birim personeli işlem penceresi =====
    // "İncele / İşlem Yap" düğmesindeki data-* değerleri pencereye yazılır; form /Basvuru/Guncelle'ye gider.
    function personelPenceresiniKur() {
        const pencere = document.getElementById('personelProcessModal');
        if (!pencere) return;

        pencere.addEventListener('show.bs.modal', function (olay) {
            const d = olay.relatedTarget.dataset;
            const yaz = (id, deger) => { document.getElementById(id).textContent = deger || '-'; };

            document.getElementById('proc-id').value = d.id;
            document.getElementById('proc-gorulen-durum').value = d.durumKodu;
            yaz('proc-takipNo', d.takip);
            yaz('proc-vatandas', d.vatandas);
            yaz('proc-kategori-mahalle', d.kategori + ' / ' + d.mahalle);
            yaz('proc-baslik', d.baslik);
            yaz('proc-aciklama', d.aciklama);
            const rozet = document.getElementById('proc-status-badge');
            rozet.className = 'badge fs-6 ' + d.rozet;
            rozet.textContent = d.durum;

            const secim = document.getElementById('proc-new-status');
            secim.replaceChildren();
            document.getElementById("hedef").value = "";
            const sonrakiler = JSON.parse(d.sonraki || '[]');
            sonrakiler.forEach(function (s) {
                const secenek = document.createElement('option');
                secenek.value = s.deger;
                secenek.textContent = s.ad;
                secim.appendChild(secenek);
            });

            // Fotoğraflar: URL'ler sunucudan (yetkili /Basvuru/Fotograf uç noktası).
            const fotoAlani = document.getElementById('proc-fotolar');
            fotoAlani.replaceChildren();
            const fotolar = JSON.parse(d.fotolar || '[]');
            if (fotolar.length === 0) {
                const yok = document.createElement('div');
                yok.className = 'col-12 text-muted small';
                yok.textContent = 'Fotoğraf yüklenmemiş.';
                fotoAlani.appendChild(yok);
            }
            fotolar.forEach(function (adres, sira) {
                const sutun = document.createElement('div');
                sutun.className = 'col-4';
                const bag = document.createElement('a');
                bag.href = adres;
                bag.target = '_blank';
                bag.rel = 'noopener';
                const img = document.createElement('img');
                img.src = adres;
                img.alt = 'Başvuru fotoğrafı ' + (sira + 1);
                img.loading = 'lazy';
                img.className = 'img-fluid rounded border basvuru-foto';
                bag.appendChild(img);
                sutun.appendChild(bag);
                fotoAlani.appendChild(sutun);
            });

            // Durum geçmişi (denetim kaydı)
            const gecmisAlani = document.getElementById('proc-gecmis');
            gecmisAlani.replaceChildren();
            const gecmis = JSON.parse(d.gecmis || '[]');
            if (gecmis.length === 0) {
                const bos = document.createElement('li');
                bos.className = 'text-muted';
                bos.textContent = 'Kayıt yok.';
                gecmisAlani.appendChild(bos);
            }
            gecmis.forEach(function (g) {
                const satir = document.createElement('li');
                satir.className = 'py-1 border-bottom';
                const ust = document.createElement('div');
                const zaman = document.createElement('span');
                zaman.className = 'text-muted me-2';
                zaman.textContent = g.zaman;
                const durum = document.createElement('strong');
                durum.textContent = g.durum;
                const rol = document.createElement('span');
                rol.className = 'text-muted ms-2';
                rol.textContent = '(' + g.rol + ')';
                ust.append(zaman, durum, rol);
                satir.appendChild(ust);
                if (g.not) {
                    const not = document.createElement('div');
                    not.className = 'text-secondary';
                    not.textContent = g.not;
                    satir.appendChild(not);
                }
                gecmisAlani.appendChild(satir);
            });
            document.getElementById('proc-detay').href = d.detay;

            const islemYok = sonrakiler.length === 0;
            document.getElementById('proc-islem-yok').classList.toggle('d-none', !islemYok);
            document.getElementById('proc-form-alanlari').disabled = islemYok;
            document.getElementById('proc-note').value = '';
        });
    }
})();
