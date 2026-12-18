"""Automated checks using fictional input in an isolated, temporary browser profile."""
from pathlib import Path
import csv,json,re
from playwright.sync_api import sync_playwright
wd=Path('Builds/Form')
wd.mkdir(exist_ok=True,parents=True)
with sync_playwright() as pp:
 b=pp.chromium.launch(channel='chrome',headless=True)
 page=b.new_page(viewport={'width':1300,'height':940},accept_downloads=True)
 errors=[]
 page.add_init_script('window.print = () => {}')
 page.on('pageerror',lambda err: errors.append(str(err)))
 page.on('dialog',lambda d:d.accept())
 page.goto(Path('Docs/PEC4_Prueba_de_usuarios.html').resolve().as_uri())
 page.screenshot(path=str(wd/'form.png'),full_page=True)
 page.click('#print')
 page.pdf(path=str(wd/'print.pdf'),format='A4',margin={k:'16mm' for k in ['top','bottom','right','left']})
 assert len(re.findall(rb'/Type\s*/Page\b',(wd/'print.pdf').read_bytes()))==1
 page.click('#guide summary');page.check('#ok')
 for j in range(5):
  page.locator('#choices button').nth(j%4).click()
  page.fill('#observed','=TEST, "métrica" — ñ' if j==0 else 'Prueba técnica de interfaz, registro ficticio')
  if j==1:page.fill('#help','Pista de ejemplo')
  page.click('#next')
 assert page.locator('#totals').is_visible()
 print(page.locator('#tablebox').inner_text())
 with page.expect_download() as w:page.click('#backup')
 fn=wd/'test.json'
 w.value.save_as(fn)
 assert json.loads(fn.read_text())['records'][0]['answers'][1]['help']=='Pista de ejemplo'
 with page.expect_download() as w:page.click('#csv')
 f=wd/'test.csv'
 w.value.save_as(f)
 rows=list(csv.reader(f.read_text(encoding='utf-8-sig').splitlines(),delimiter=';'))
 assert len(rows)==6 and rows[1][5].startswith("'=") and 'ñ' in rows[1][5]
 page.reload()
 assert page.is_checked('#ok')
 page.click('#clear')
 assert not page.is_checked('#ok')
 page.set_input_files('#loadfile',str(fn));page.wait_for_function("()=>document.getElementById('ok').checked")
 page.click('#new');assert not page.is_checked('#ok')
 page.set_viewport_size({'width':390,'height':845})
 print('mobile',page.evaluate('document.documentElement.scrollWidth'))
 page.screenshot(path=str(wd/'mobile.png'),full_page=True)
 assert page.evaluate('document.documentElement.scrollWidth') <= 390
 page.click('#stats')
 print('mobile totals',page.evaluate('document.documentElement.scrollWidth'))
 assert page.evaluate('document.documentElement.scrollWidth')<=390
 print('Errors',errors)
 assert not errors
 page.set_input_files('#loadfile',str(f))
 page.wait_for_function("()=>document.getElementById('info').textContent.includes('No se pudo')")
 page.click('#session')
 assert json.loads(page.evaluate("localStorage.getItem('DNL-observaciones-v1-1.0.0-rc.1')"))['records'][0]['ok']
 b.close()
 print('PASS: save, restore, reset, CSV, JSON, invalid file, print layout, two viewports.')
