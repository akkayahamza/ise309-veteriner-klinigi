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
    await page.getByRole('heading', {name:'Veteriner Kliniği'}).waitFor();
    await page.screenshot({ path: path.join(out, 'ana-sayfa.png') });
    await page.goto(base+'/Hesap/Giris');
    await page.getByLabel('E-posta').fill(process.env.ISE309_QA_UYE);
    await page.getByLabel('Parola').fill(process.env.ISE309_QA_PAROLA);
    await page.getByRole('button',{name:'Giriş yap'}).click();
    await page.getByRole('link',{name:'Evcil hayvanlarım'}).waitFor();
    await page.goto(base+'/Randevular');
    await page.getByText('Rutin kontrol',{exact:false}).waitFor();
    await page.screenshot({ path: path.join(out, 'randevu-muayene.png') });
    await page.setViewportSize({width:360,height:800});
    await page.goto(base+'/Hayvanlar');
    await page.getByRole('heading',{name:'Misket'}).waitFor();
    if (!(await page.evaluate(() => document.documentElement.scrollWidth === innerWidth)))
      throw new Error('360 px ekranda yatay taşma var.');
    console.log('Chromium: gerçek ekran görüntüleri ve 360 px yerleşim doğrulandı.');
  } finally { await browser.close(); }
})().catch(e => { console.error(e); process.exitCode=1; });
