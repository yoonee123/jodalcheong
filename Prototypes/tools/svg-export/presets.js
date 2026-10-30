/* presets.js — 찍기 모드(?shot=)가 없는 시안의 상태를 페이지 JS 로 띄운다 (시안 파일은 고치지 않는다)
   export.ps1 이 shots.csv 의 preset 칸("이름:상태")을 보고 window.__svgPresets[이름](상태) 를 부른다.
   끝나면 찍기 모드처럼: 시안 보기 도구를 숨기고, 움직임을 멈추고, 1920×1080 에 1:1 로 그린 한 장으로 둔다. */
(() => {
'use strict';
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
function addStyle(css) { const s = document.createElement('style'); s.textContent = css; document.head.appendChild(s); }
async function fontsReady(faces) {
  await Promise.all(faces.map((f) => document.fonts.load(f, '가A0').catch(() => null)));
  await document.fonts.ready;
}

window.__svgPresets = {
  // T01 압착 (밸브 핸들) — testing: 시료를 올린 뒤 조종을 기다리는 첫 모습 (낙하·내열 찍기 모드의 testing 과 같다)
  //                        result-pass · result-fail: 시안 도구의 "결과 (판정 뒤)" 장면 (결과 상태 합격·미달)
  async t01(state) {
    const C = window.__crank;
    if (!C) throw new Error('window.__crank 가 없다 — T01_press_pump.html 이 아니다');
    await fontsReady(['44px "Do Hyeon"', '24px "IBM Plex Sans KR"', '500 24px "IBM Plex Sans KR"', '700 24px "IBM Plex Sans KR"', '28px DotGothic16']);
    // 도구를 접어야 방이 화면 높이 전체(6배)로 그려진다. 접은 뒤 도구는 숨긴다
    const tool = document.getElementById('tool');
    if (!tool.classList.contains('is-collapsed')) document.getElementById('toolToggle').click();
    addStyle('.tool { display: none !important; } *, *::before, *::after { animation: none !important; transition: none !important; } .stamp.show { opacity: 1; }');
    window.dispatchEvent(new Event('resize'));
    await sleep(100);
    if (state === 'testing') {
      C.applyScene('test');
      for (let i = 0; i < 600 && C.P.state !== 'ready'; i++) C.step(1 / 60);
    } else if (state === 'result-pass' || state === 'result-fail') {
      C.S.outcome = state === 'result-pass' ? 'pass' : 'fail';
      C.applyScene('result');
    } else throw new Error(`T01 에 없는 상태: ${state} (testing · result-pass · result-fail)`);
    // 시간을 멈춘다: 다음 프레임부터 움직이지 않게 하고, 지금 상태로 한 번 그린다
    window.requestAnimationFrame = () => 0;
    await sleep(120);
    C.advance(0);
    await document.fonts.ready;
    await sleep(60);
    return `T01 ${state} · 판 상태 ${C.P.state} · 결과 ${C.S.outcome}`;
  },
};
})();
