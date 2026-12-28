import os
from playwright.sync_api import sync_playwright
from pathlib import Path
with sync_playwright() as p:
    browser=p.chromium.launch(executable_path=os.environ.get('CHROMIUM_PATH'),args=['--no-sandbox'])
    page=browser.new_page(viewport={'width':390,'height':844},is_mobile=True,has_touch=True)
    errors=[]
    page.on('pageerror',lambda error: errors.append(str(error)))
    page.goto(Path('KathmanduRacing-Trial.html').resolve().as_uri())
    page.get_by_text('Start race').tap()
    page.wait_for_timeout(500)
    assert page.evaluate('racing && speed>0 && elapsed>0')
    page.keyboard.down('ArrowRight')
    assert page.evaluate("held.has('ArrowRight')")
    page.keyboard.up('ArrowRight')
    result=page.evaluate('''() => {
      reset();racing=true;for(let i=0;i<40000&&racing;i++){
        const b=gates[gate],turn=Math.atan2(b[0]-x,b[1]-z)-heading;
        const steer=Math.atan2(Math.sin(turn),Math.cos(turn));
        held.clear();if(Math.abs(steer)>.012)held.add(steer>0?'ArrowRight':'ArrowLeft');
        if(speed>5)held.add('ArrowDown');tick(.02);
      }return [racing,gate,gates.length,elapsed];}''')
    assert not result[0] and result[1]==result[2],result
    page.get_by_text('Race again').tap()
    assert page.evaluate('racing && gate===1')
    assert not errors,errors
    print('Browser launch, touch start, keyboard steering, simulated race finish and restart passed',result)
    browser.close()
