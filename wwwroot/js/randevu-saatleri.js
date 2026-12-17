(() => {
    const form = document.querySelector('[data-saat-formu]');
    if (!form || !window.fetch) return;
    const native = form.querySelector('[name="RandevuTarihi"]');
    const nativeGroup = form.querySelector('[data-saat-yedek]');
    const panel = form.querySelector('[data-saat-paneli]');
    const gun = form.querySelector('#randevu-gun');
    const vet = form.querySelector('[name="VeterinerId"]');
    const hayvan = form.querySelector('[name="EvcilHayvanId"]');
    const id = form.querySelector('[name="Id"]');
    const secenekler = form.querySelector('[data-saatler]');
    const mesaj = form.querySelector('[data-saat-mesaj]');
    const kaydet = form.querySelector('[type="submit"]');
    let istek = 0;
    gun.value = native.value.slice(0, 10);
    panel.hidden = false;
    nativeGroup.hidden = true;
    native.required = false;
    gun.required = true;

    async function yenile(korunan = '') {
        const buIstek = ++istek;
        native.value = '';
        nativeGroup.hidden = true;
        native.required = false;
        kaydet.disabled = true;
        secenekler.replaceChildren();
        if (!hayvan.value || !vet.value || !gun.value) {
            mesaj.textContent = 'Müsait saatleri görmek için hayvan, veteriner ve tarih seçin.';
            return;
        }
        if (!gun.validity.valid) {
            mesaj.textContent = 'Bugünden itibaren 90 gün içinden bir tarih seçin.';
            return;
        }
        mesaj.textContent = 'Müsait saatler kontrol ediliyor…';
        try {
            const url = new URL(form.dataset.saatFormu, window.location.href);
            url.search = new URLSearchParams({ hayvan: hayvan.value, veteriner: vet.value, gun: gun.value, id: id.value });
            const cevap = await fetch(url, { headers: { Accept: 'application/json' }, cache: 'no-store' });
            if (!cevap.ok || !cevap.headers.get('content-type')?.includes('application/json')) throw new Error('Saatler alınamadı');
            const saatler = await cevap.json();
            if (buIstek !== istek) return;
            mesaj.textContent = saatler.some(dilim => !dilim.dolu)
                ? 'Uygun bir saat seçin. Dolu saatler seçilemez.'
                : 'Bu gün boş saat yok. Başka bir tarih veya veteriner seçin.';
            for (const { saat, dolu } of saatler) {
                const etiket = document.createElement('label');
                const radio = document.createElement('input');
                const metin = document.createElement('span');
                radio.type = 'radio';
                radio.name = 'SecilenSaat';
                radio.value = saat;
                radio.disabled = dolu;
                radio.checked = !dolu && korunan.slice(11, 16) === saat;
                metin.textContent = saat;
                if (dolu) {
                    const durum = document.createElement('small');
                    durum.textContent = 'Dolu';
                    metin.append(durum);
                }
                radio.addEventListener('change', () => {
                    native.value = gun.value + 'T' + saat;
                    kaydet.disabled = false;
                });
                etiket.append(radio, metin);
                secenekler.append(etiket);
                if (radio.checked) {
                    native.value = gun.value + 'T' + saat;
                    kaydet.disabled = false;
                }
            }
        } catch (hata) {
            if (buIstek !== istek) return;
            mesaj.textContent = 'Saatleri listeleyemedik. Saati elle girebilirsiniz; uygunluğu kaydederken kontrol ederiz.';
            nativeGroup.hidden = false;
            native.required = true;
            native.value = korunan || gun.value + 'T09:00';
            kaydet.disabled = false;
        }
    }
    for (const alan of [gun, vet, hayvan]) alan.addEventListener('change', () => yenile());
    yenile(native.value);
})();
