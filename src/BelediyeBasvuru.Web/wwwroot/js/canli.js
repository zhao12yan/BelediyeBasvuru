const baglanti = new signalR.HubConnectionBuilder().withUrl('/canli').withAutomaticReconnect().build();
const uyari = document.querySelector('#canli');
async function say() {
    try {
        const cevap = await fetch('/Bildirim/Sayi');
        const sayi = await cevap.json();
        document.querySelector('#sayi').textContent = sayi || '';
    } catch { uyari.textContent = 'Bildirimler için sayfayı yenileyin.'; }
}
async function baslat() {
    try { await baglanti.start(); uyari.textContent = ''; await say(); }
    catch { uyari.textContent = 'Bağlantı bekleniyor…'; setTimeout(baslat, 6000); }
}
baglanti.on('Yenile', () => { say(); uyari.textContent = 'Yeni bildirim geldi'; });
baglanti.on('IsDegisti', () => { uyari.textContent = 'İş listesi değişti'; uyari.href='/Basvuru/Personel'; });
baglanti.onreconnecting(() => uyari.textContent = 'Yeniden bağlanıyor…');
baglanti.onreconnected(() => { uyari.textContent = 'Bağlantı kuruldu'; say(); });
baglanti.onclose(() => setTimeout(baslat, 5000));
baslat();
