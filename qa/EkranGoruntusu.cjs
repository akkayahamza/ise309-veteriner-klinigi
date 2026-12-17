const { chromium } = require(process.env.ISE309_PLAYWRIGHT);
const { mkdirSync } = require('node:fs');
const path = require('node:path');
(async () => {
  const browser = await chromium.launch({
    executablePath: process.env.ISE309_EDGE,
    headless: true,
    args: ['--disable-crash-reporter', '--disable-breakpad', '--no-first-run']
  });
  try {
    const out = path.join(__dirname, '..', 'docs');
    mkdirSync(out, { recursive: true });
    const page = await browser.newPage({ viewport: { width: 1280, height: 850 }, locale: 'tr-TR' });
    const base = process.env.ISE309_URL;
    await page.goto(base);
    await page.getByRole('heading', {name:'Bir sonraki ziyaretiniz.'}).waitFor();
    await page.screenshot({ path: path.join(out, 'ana-sayfa.png') });
    await page.goto(base+'/Hesap/Giris');
    await page.getByLabel('E-posta').fill(process.env.ISE309_QA_UYE);
    await page.getByLabel('Parola').fill(process.env.ISE309_QA_PAROLA);
    await page.getByRole('button',{name:'Giriş yap'}).click();
    await page.getByRole('navigation').getByRole('link',{name:'Evcil hayvanlarım'}).waitFor();
    await page.goto(base+'/Randevular');
    await page.getByText('Rutin kontrol',{exact:false}).waitFor();
    await page.screenshot({ path: path.join(out, 'randevu-muayene.png') });
    await page.goto(base+'/Randevular/Duzenle');
    await page.getByRole('heading', {name:'Talep nasıl ilerler?'}).waitFor();
    await page.locator('.form-alanlari select').first().waitFor();
    await page.selectOption('#EvcilHayvanId', { index: 1 });
    await page.selectOption('#VeterinerId', { index: 1 });
    await page.locator('#randevu-gun').fill(process.env.ISE309_QA_GUN);
    await page.getByRole('radio', {name:'11:30', exact:true}).waitFor({state:'attached'});
    const busy = page.locator('.saatler label').filter({hasText:'10:00'});
    const save = page.getByRole('button',{name:'Talebi kaydet'});
    if (!(await busy.isVisible()) || !(await busy.getByText('Dolu',{exact:true}).isVisible()) ||
        !(await busy.getByRole('radio').isDisabled()))
      throw new Error('Dolu saat görünür ve seçilemez olmalı.');
    const kutu = await busy.boundingBox();
    await page.mouse.click(kutu.x + kutu.width / 2, kutu.y + kutu.height / 2);
    if (!(await save.isDisabled()) || (await page.locator('#RandevuTarihi').inputValue()) !== '')
      throw new Error('Dolu saate tıklamak saati seçti.');
    await page.getByText('11:30', {exact:true}).click();
    if (await page.locator('#RandevuTarihi').inputValue() !== process.env.ISE309_QA_GUN+'T11:30')
      throw new Error('Seçilen saat kayda taşınmadı.');
    if (!(await save.isEnabled()))
      throw new Error('Saat seçilince kaydet açılamadı.');
    const secili = page.locator('.saatler input:checked + span');
    const renk = () => secili.evaluate(el => getComputedStyle(el).backgroundColor);
    const hoverRengi = await renk();
    await page.mouse.move(0, 0);
    if (hoverRengi !== await renk()) throw new Error('Secili saatin zemini fareyle degisiyor.');
    await page.screenshot({ path: path.join(out, 'randevu-formu.png') });
    await page.setViewportSize({width:320,height:760});
    if (!(await page.evaluate(() => document.documentElement.scrollWidth === innerWidth)))
      throw new Error('320 px saat seçiminde yatay taşma var.');
    await page.setViewportSize({width:360,height:800});
    for (const route of ['/', '/Randevular', '/Randevular/Duzenle', '/Hayvanlar', '/Hesap/Giris']) {
      const screen = route === '/Hesap/Giris' || route === '/' ? await browser.newPage({viewport:{width:320,height:760}}) : page;
      await screen.setViewportSize({width:320,height:760});
      await screen.goto(base + route);
      if (!(await screen.evaluate(() => document.documentElement.scrollWidth === innerWidth)))
        throw new Error('320 px yatay taşma: ' + route);
      if (route === '/') {
        if (!(await screen.locator('.hero-gorsel img').evaluate(img => img.complete && img.naturalWidth > 0)))
          throw new Error('Klinik çizimi yüklenmedi.');
        await screen.screenshot({path:path.join(process.env.TEMP,'ana-sayfa-mobil.png'),fullPage:true});
      }
      if (screen !== page) await screen.close();
    }
    await page.goto(base+'/Hayvanlar');
    await page.getByRole('heading',{name:'Misket'}).waitFor();
    if (!(await page.evaluate(() => document.documentElement.scrollWidth === innerWidth)))
      throw new Error('320 px ekranda yatay taşma var.');
    console.log('Chromium: gerçek ekran görüntüleri ve 320 px yerleşim doğrulandı.');
  } finally { await browser.close(); }
})().catch(e => { console.error(e); process.exitCode=1; });
