/* dom2svg.js — 시안 페이지 안에서 도는 DOM → SVG 변환기 (Figma 로 가져와 고칠 수 있게)
   export.ps1 이 페이지에 넣고 window.__dom2svg.run(opts) 를 부른다. 외부 라이브러리 없음.

   다루는 것
   - 상자: 배경색, 테두리(실선·점선·끊은 선·이중선, 변마다 다른 두께·색, 테두리로 만든 삼각형), 딱딱한 그림자(안·밖, 여러 겹),
     linear-gradient·repeating-linear-gradient 배경(끊긴 색 띠는 사각형·다각형으로, 부드러운 것은 <linearGradient>)
   - 글자: 글자 노드마다 <text> 하나, 줄마다 <tspan x y>. 글꼴에 없는 글자(숫자 글꼴의 한글 등)는 그 글자를 실제로 그린 글꼴의 <tspan>.
     8방향 글자 그림자(외곽)는 뒤에 굵은 선을 두른 같은 글자 한 벌로
   - 배율(opts.scale, 기본 1): 페이지는 그대로 재고, 쓸 때 좌표·크기·글자 크기·자간·선 굵기·그림자·변환 이동을 모두 배율로 곱한다
     (겉 크기만 줄이지 않는다 — viewBox 도 배율을 곱한 크기)
   - 도트 그림: <canvas> → 정수배로 키운 PNG <image> (가장 가까운 픽셀). 출력이 캔버스보다 작으면 같은 색 칸을 도트 1칸으로 되돌린 뒤
     정수배로 키운다 (6배 방 그림 → 320×180 → 절반 판 3배). 캔버스에 걸린 CSS filter 는 그림에 구워 넣는다
   - 안에 든 <svg>: 계산된 색·선을 속성으로 옮겨 <g> 로
   - 회전·크기 변환은 <g transform="matrix(…)">, 투명도는 <g opacity>, 넘치는 칸은 clip-path
   - ::before·::after 는 잠시 진짜 span 으로 바꿔 그린 뒤 되돌린다
   - CSS filter(grayscale·brightness·opacity)는 결과 색으로 칠한다. foreignObject·CSS 필터·블렌드는 쓰지 않는다
   못 다루는 것(경고로 알린다): 흐린 그림자(딱딱하게 바꿈), radial·conic 그라디언트, url() 배경 그림, 목록 표시(::marker), 둥근 모서리, <img>
*/
(() => {
'use strict';
const SVGNS = 'http://www.w3.org/2000/svg';
const XLINK = 'http://www.w3.org/1999/xlink';

// 큰 덩어리의 레이어 이름: 클래스(또는 #id) → [영문 id, 한국어 이름]. 같은 이름이 또 나오면 id 뒤에 -2, -3 …
const NAMES = {
  '#stage': ['room-art', '방 그림'],
  frame: ['ui', 'UI 틀'],
  hud: ['hud', '일차 · 일시정지'], day: ['day-chip', '일차 칩'], pause: ['pause-button', '일시정지 버튼'],
  guide: ['guide', '안내 문구'], bubble: ['bubble', '직원 말풍선'], marker: ['marker', '상호작용 표시'], plate: ['door-plate', '문패 글자'],
  dim: ['dim', '어둡게 덮기'], toast: ['toast', '토스트'],
  box: ['doc-box', '문서 상자'], plaque: ['title-plaque', '제목 패'], paper: ['paper', '종이'], scroll: ['doc-body', '본문 (넘겨 읽기)'],
  foot: ['button-row', '아래 버튼 줄'], 'foot-row': ['buttons', '버튼들'], secbar: ['section-bar', '칸 띠'], cells: ['cells', '칸 표'],
  meta: ['doc-meta', '문서 번호 · 오늘 건수'], head: ['doc-head', '머리'], 'head-meta': ['head-meta', '머리 오른쪽'], vhead: ['doc-head', '머리'],
  'sheet-btn': ['button', '버튼'], count: ['count-chip', '오늘 건수'], docno: ['doc-no', '문서 번호'], keybox: ['criteria-box', '합격기준 칸'],
  p2head: ['request-summary', '요청 요약'], sum: ['summary-cell', '요약 칸'], status: ['status', '상태'], vt: ['vendor-table', '업체 서류 표'],
  'pick-btn': ['pick-button', '선정 버튼'], 'pick-stamp': ['pick-stamp', '선정 도장'], checks: ['trap-checklist', '함정 체크리스트'],
  rows: ['rows', '항목 줄'], vstamp: ['verdict-stamp', '판정 도장'], vside: ['head-side', '머리 오른쪽'], reasons: ['reasons', '이유 줄'],
  policy: ['policy-card', '정책 카드'], total: ['score-panel', '점수 칸'], evals: ['score-cells', '점수들'], bar: ['bar', '막대'], fill: ['bar-fill', '막대 채움'],
  'bar-text': ['bar-text', '막대 설명'], fine: ['fine-print', '작은 안내'],
  news: ['news-clip', '가상 신문'], 'news-mast': ['news-mast', '제호'], hint: ['hint-note', '유의사항 쪽지'], lines: ['ledger', '처리 내역'],
  money: ['money', '수입 · 지출'], wallet: ['wallet', '보유 수수료'], slots: ['equipment-slots', '장비 칸들'], slot: ['equipment-slot', '장비 칸'],
  tile: ['icon-tile', '아이콘 칸'], detail: ['detail', '고른 장비'], 'detail-head': ['detail-head', '고른 장비 이름'], specs: ['specs', '성능 줄'],
  alert: ['alert', '알림 띠'], tag: ['tag', '꼬리표'], 'lab-tag': ['lab-tag', '실험실 꼬리표'], lock: ['lock', '자물쇠'], stamp: ['stamp', '도장'],
  org: ['doc-no', '문서 번호'], 'notice-title': ['notice-title', '공문 제목'], 'notice-meta': ['notice-meta', '수신 · 회부'],
  'notice-box': ['notice-table', '사유 표'], 'notice-foot': ['notice-foot', '끝 · 서명'], seal: ['seal', '직인'], sign: ['signature', '서명'],
  'award-head': ['award-head', '머리'], nameplate: ['nameplate', '명패'], ladder: ['rank-ladder', '직급 사다리'], 'next-note': ['next-note', '다음 직급 안내'],
  console: ['test-console', '시험 제어반'], 'c-head': ['console-head', '제어반 머리'], 'c-item': ['console-item', '품목 · 합격기준'],
  readout: ['readout', '큰 숫자'], vgauge: ['height-gauge', '세로 게이지'], vband: ['gauge-band', '규격 띠'], vmark: ['gauge-mark', '지금 높이 선'],
  vfill: ['gauge-fill', '게이지 채움'], band: ['bar-band', '막대 띠'], tick: ['bar-tick', '기준선'], pad: ['pad', '조종 버튼 줄'],
  controls: ['controls', '조종 버튼'], ctl: ['control-button', '조종 버튼'], act: ['action-button', '큰 버튼'], quit: ['quit-button', '그만두기'],
  rate: ['rate-dial', '가압 속도 계기'], crank: ['crank', '핸들 칸'], over: ['overload-bar', '과부하 막대'],
  sheet: ['sheet', '서류 카드'], 'sheet-head': ['sheet-head', '서류 머리'], howbox: ['how-box', '장비 사용 방법'],
};
// ::before·::after → [영문 id, 한국어 이름] (주인 클래스 기준)
const PSEUDO_NAMES = {
  bubble: ['bubble-tail', '말풍선 꼬리'], marker: ['marker-tail', '표시 꼬리'], news: ['tape', '테이프'], nameplate: ['nameplate-base', '명패 받침'],
  lock: ['lock-shackle', '자물쇠 고리'], ladder: ['ladder-link', '사다리 이음'], checks: ['checkbox', '체크 칸'], 'ai-btn': ['ai-icon-line', 'AI 아이콘 줄'],
};
const GENERIC = new Set(['serif', 'sans-serif', 'monospace', 'cursive', 'fantasy', 'system-ui', 'ui-serif', 'ui-sans-serif', 'ui-monospace', 'ui-rounded', 'emoji', 'math', 'fangsong']);
const SKIP = new Set(['SCRIPT', 'STYLE', 'LINK', 'META', 'TITLE', 'TEMPLATE', 'NOSCRIPT', 'HEAD']);

// ---------- 작은 도구 ----------
const n = (v) => { const r = Math.round(v * 100) / 100; return Object.is(r, -0) ? '0' : String(r); };
// 변환 행렬은 더 자세히 (회전 성분을 소수 둘째 자리로 자르면 원점에서 먼 곳이 몇 px 밀린다)
const nm = (v, d) => { const k = 10 ** d, r = Math.round(v * k) / k; return Object.is(r, -0) ? '0' : String(r); };
// s = 배율: 안쪽 좌표도 배율을 곱해 쓰므로 이동(e, f)만 곱한다
const matrix = (m, s = 1) => `matrix(${[m.a, m.b, m.c, m.d].map((v) => nm(v, 6)).join(' ')} ${nm(m.e * s, 3)} ${nm(m.f * s, 3)})`;
const escText = (s) => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const escAttr = (s) => escText(s).replace(/"/g, '&quot;');
// 괄호 안은 건너뛰고 나눈다
function splitTop(s, sep = ',') {
  const out = []; let depth = 0, cur = '';
  for (const ch of s) {
    if (ch === '(') depth++; else if (ch === ')') depth--;
    if (depth === 0 && (sep === ' ' ? /\s/.test(ch) : ch === sep)) { if (cur.trim()) out.push(cur.trim()); cur = ''; } else cur += ch;
  }
  if (cur.trim()) out.push(cur.trim());
  return out;
}
// 길이 식(px·%·calc)을 px 로. basis = % 의 기준 길이
function len(expr, basis) {
  expr = String(expr).trim();
  if (/^-?[\d.]+(e-?\d+)?px$/.test(expr)) return parseFloat(expr);
  if (/^-?[\d.]+%$/.test(expr)) return (parseFloat(expr) / 100) * basis;
  if (/^-?[\d.]+$/.test(expr)) return parseFloat(expr);
  const m = expr.match(/^calc\((.*)\)$/s);
  const body = (m ? m[1] : expr).replace(/(-?[\d.]+)%/g, (_, v) => `(${(parseFloat(v) / 100) * basis})`).replace(/px/g, '');
  if (!/^[\d.\s+\-*/()e]+$/.test(body)) return NaN;
  try { return Function(`"use strict";return (${body});`)(); } catch (_) { return NaN; }
}

// ---------- 색 ----------
const colorCtx = document.createElement('canvas').getContext('2d');
function parseColor(s) {
  if (!s) return null;
  s = s.trim();
  if (s === 'transparent' || s === 'none' || s === '') return null;
  let m;
  const alpha = (v) => (v === undefined ? 1 : v.endsWith('%') ? parseFloat(v) / 100 : parseFloat(v));
  if ((m = s.match(/^rgba?\(\s*([\d.]+)[,\s]+([\d.]+)[,\s]+([\d.]+)(?:\s*[,/]\s*([\d.]+%?))?\s*\)$/))) {
    const c = { r: +m[1], g: +m[2], b: +m[3], a: alpha(m[4]) };
    return c.a <= 0.001 ? null : c;
  }
  if ((m = s.match(/^color\(srgb\s+([-\d.e]+)\s+([-\d.e]+)\s+([-\d.e]+)(?:\s*\/\s*([\d.]+%?))?\s*\)$/))) {
    const c = { r: +m[1] * 255, g: +m[2] * 255, b: +m[3] * 255, a: alpha(m[4]) };
    return c.a <= 0.001 ? null : c;
  }
  if ((m = s.match(/^#([0-9a-f]{3,8})$/i))) {
    let h = m[1];
    if (h.length <= 4) h = [...h].map((x) => x + x).join('');
    const c = { r: parseInt(h.slice(0, 2), 16), g: parseInt(h.slice(2, 4), 16), b: parseInt(h.slice(4, 6), 16), a: h.length === 8 ? parseInt(h.slice(6, 8), 16) / 255 : 1 };
    return c.a <= 0.001 ? null : c;
  }
  colorCtx.fillStyle = '#010203'; colorCtx.fillStyle = s;
  const t = colorCtx.fillStyle;
  if (t === '#010203' || t === s) return null;
  return parseColor(t);
}
const clamp255 = (v) => Math.max(0, Math.min(255, v));
const hex = (c) => '#' + [c.r, c.g, c.b].map((v) => Math.round(clamp255(v)).toString(16).padStart(2, '0')).join('');
const sameColor = (a, b) => (!a && !b) || (a && b && Math.round(a.r) === Math.round(b.r) && Math.round(a.g) === Math.round(b.g) && Math.round(a.b) === Math.round(b.b) && Math.abs(a.a - b.a) < 0.004);

// CSS filter (grayscale·brightness·opacity) → 결과 색. 바깥 요소의 필터는 안쪽 필터 다음에 걸린다
function parseFilter(s) {
  if (!s || s === 'none') return [];
  return splitTop(s, ' ').map((f) => {
    const m = f.match(/^([a-z-]+)\((.*)\)$/);
    if (!m) return null;
    const v = m[2].trim();
    return { fn: m[1], v: v === '' ? 1 : v.endsWith('%') ? parseFloat(v) / 100 : parseFloat(v), src: f };
  }).filter(Boolean);
}
function filterColor(c, list, warn) {
  if (!c) return c;
  let { r, g, b, a } = c;
  for (const f of list) {
    if (f.fn === 'grayscale') {
      const k = 1 - Math.min(1, f.v);
      const R = (0.2126 + 0.7874 * k) * r + (0.7152 - 0.7152 * k) * g + (0.0722 - 0.0722 * k) * b;
      const G = (0.2126 - 0.2126 * k) * r + (0.7152 + 0.2848 * k) * g + (0.0722 - 0.0722 * k) * b;
      const B = (0.2126 - 0.2126 * k) * r + (0.7152 - 0.7152 * k) * g + (0.0722 + 0.9278 * k) * b;
      r = R; g = G; b = B;
    } else if (f.fn === 'brightness') { r *= f.v; g *= f.v; b *= f.v; }
    else if (f.fn === 'opacity') a *= Math.min(1, f.v);
    else warn(`CSS filter ${f.fn}() 는 색에 반영하지 못했다`);
  }
  return { r: clamp255(r), g: clamp255(g), b: clamp255(b), a };
}

// ---------- 사각형 연산 ----------
const R = (x, y, w, h) => ({ x, y, w, h });
// 상자 가장자리를 정수 픽셀에 맞춘다 (Chrome 이 칠할 때처럼 — Figma 에서도 위치·크기가 정수로 보인다)
const snap = (r) => { const x0 = Math.round(r.x), y0 = Math.round(r.y); return R(x0, y0, Math.round(r.x + r.w) - x0, Math.round(r.y + r.h) - y0); };
function inter(a, b) {
  const x = Math.max(a.x, b.x), y = Math.max(a.y, b.y), r = Math.min(a.x + a.w, b.x + b.w), btm = Math.min(a.y + a.h, b.y + b.h);
  return r > x && btm > y ? R(x, y, r - x, btm - y) : null;
}
// a 에서 b 를 뺀 영역을 겹치지 않는 사각형들로
function diff(a, b) {
  const i = inter(a, b);
  if (!i) return [a];
  const out = [];
  if (i.y > a.y) out.push(R(a.x, a.y, a.w, i.y - a.y));
  if (i.y + i.h < a.y + a.h) out.push(R(a.x, i.y + i.h, a.w, a.y + a.h - i.y - i.h));
  if (i.x > a.x) out.push(R(a.x, i.y, i.x - a.x, i.h));
  if (i.x + i.w < a.x + a.w) out.push(R(i.x + i.w, i.y, a.x + a.w - i.x - i.w, i.h));
  return out.filter((r) => r.w > 0.01 && r.h > 0.01);
}
// 볼록 다각형을 반평면 nx·x + ny·y ≥ d 로 자른다
function clipHalf(poly, nx, ny, d) {
  const out = [];
  for (let i = 0; i < poly.length; i++) {
    const a = poly[i], b = poly[(i + 1) % poly.length];
    const da = nx * a.x + ny * a.y - d, db = nx * b.x + ny * b.y - d;
    if (da >= -1e-9) out.push(a);
    if ((da >= -1e-9) !== (db >= -1e-9)) { const t = da / (da - db); out.push({ x: a.x + (b.x - a.x) * t, y: a.y + (b.y - a.y) * t }); }
  }
  return out;
}
const rectPoly = (r) => [{ x: r.x, y: r.y }, { x: r.x + r.w, y: r.y }, { x: r.x + r.w, y: r.y + r.h }, { x: r.x, y: r.y + r.h }];
function dedupe(poly) {
  const out = [];
  for (const p of poly) { const q = out[out.length - 1]; if (!q || Math.abs(q.x - p.x) > 0.01 || Math.abs(q.y - p.y) > 0.01) out.push(p); }
  if (out.length > 1 && Math.abs(out[0].x - out[out.length - 1].x) < 0.01 && Math.abs(out[0].y - out[out.length - 1].y) < 0.01) out.pop();
  return out;
}
// 다각형이 축에 맞는 사각형이면 그 사각형
function polyAsRect(poly) {
  if (poly.length !== 4) return null;
  const xs = [...new Set(poly.map((p) => Math.round(p.x * 100)))], ys = [...new Set(poly.map((p) => Math.round(p.y * 100)))];
  if (xs.length !== 2 || ys.length !== 2) return null;
  for (const p of poly) if (!xs.includes(Math.round(p.x * 100)) || !ys.includes(Math.round(p.y * 100))) return null;
  const x0 = Math.min(...xs) / 100, x1 = Math.max(...xs) / 100, y0 = Math.min(...ys) / 100, y1 = Math.max(...ys) / 100;
  return R(x0, y0, x1 - x0, y1 - y0);
}

// ---------- 그림자 목록 (box-shadow·text-shadow 계산값: "rgb(…) 4px 4px 0px 0px inset, …") ----------
function parseShadows(s) {
  if (!s || s === 'none') return [];
  return splitTop(s).map((one) => {
    const toks = splitTop(one, ' ');
    let c = null, inset = false; const nums = [];
    for (const t of toks) {
      if (t === 'inset') inset = true;
      else if (/^-?[\d.]/.test(t)) nums.push(parseFloat(t));
      else c = t;
    }
    return { c: parseColor(c), dx: nums[0] || 0, dy: nums[1] || 0, blur: nums[2] || 0, spread: nums[3] || 0, inset };
  });
}

// ---------- 글꼴이 그 글자를 갖고 있나 (웹 글꼴은 unicode-range, 로컬 제목 글꼴은 export.ps1 이 읽어 준 cmap) ----------
function parseRanges(s) {
  const out = [];
  for (const tok of s.split(',')) {
    const m = tok.trim().match(/^U\+([0-9A-F?]+)(?:-([0-9A-F]+))?$/i);
    if (!m) continue;
    if (m[1].includes('?')) out.push([parseInt(m[1].replace(/\?/g, '0'), 16), parseInt(m[1].replace(/\?/g, 'F'), 16)]);
    else out.push([parseInt(m[1], 16), parseInt(m[2] || m[1], 16)]);
  }
  return out;
}

function run(opts = {}) {
  const W = opts.width || 1920, H = opts.height || 1080;
  // 배율: W·H 와 잰 값은 페이지 px 그대로 두고, SVG 에 쓰는 길이만 ns() 로 곱한다
  const S = opts.scale || 1;
  const ns = (v) => n(v * S);
  const familyMap = opts.familyMap || {};
  const cmaps = opts.cmaps || {};
  const warnings = new Set();
  const warn = (m) => warnings.add(m);
  const stats = { text: 0, rect: 0, path: 0, image: 0, line: 0, svg: 0, group: 0 };
  const defs = [];
  let defNo = 0;
  const usedIds = new Map();
  const fontsUsed = new Set();
  let filters = [];          // 바깥 → 안 순서의 필터 목록들
  let xformDepth = 0;        // 변환된 <g> 안이면 > 0 (화면 밖 자르기를 하지 않는다)
  let curSC = [];            // 지금 쌓임 맥락에 미뤄 둔 z-index 요소들

  const filt = (c) => {
    if (!c || !filters.length) return c;
    let out = c;
    for (let i = filters.length - 1; i >= 0; i--) out = filterColor(out, filters[i], warn);
    return out;
  };
  const filterString = () => filters.slice().reverse().flat().map((f) => f.src).join(' ');
  const uid = (base) => { const k = (usedIds.get(base) || 0) + 1; usedIds.set(base, k); return k === 1 ? base : `${base}-${k}`; };
  const paint = (c, kind = 'fill') => (c ? { [kind]: hex(c), [`${kind}-opacity`]: c.a < 1 ? n(c.a) : undefined } : { [kind]: 'none' });

  // ---------- 모양 노드 ----------
  function rectNode(r, c, extra = {}) {
    if (!c || r.w <= 0.01 || r.h <= 0.01) return null;
    if (xformDepth === 0) { r = inter(r, R(-8, -8, W + 16, H + 16)); if (!r) return null; }
    stats.rect++;
    return { tag: 'rect', attrs: { x: ns(r.x), y: ns(r.y), width: ns(r.w), height: ns(r.h), ...paint(c), ...extra } };
  }
  function rectsNode(rects, c) {
    rects = rects.filter((r) => r.w > 0.01 && r.h > 0.01);
    if (!c || !rects.length) return null;
    if (rects.length === 1) return rectNode(rects[0], c);
    stats.path++;
    return { tag: 'path', attrs: { d: rects.map((r) => `M${ns(r.x)} ${ns(r.y)}h${ns(r.w)}v${ns(r.h)}h${ns(-r.w)}Z`).join(''), ...paint(c) } };
  }
  function polyNode(poly, c) {
    poly = dedupe(poly);
    if (!c || poly.length < 3) return null;
    const asRect = polyAsRect(poly);
    if (asRect) return rectNode(asRect, c);
    stats.path++;
    return { tag: 'path', attrs: { d: 'M' + poly.map((p) => `${ns(p.x)} ${ns(p.y)}`).join('L') + 'Z', ...paint(c) } };
  }
  const push = (out, nd) => { if (nd) out.push(nd); };

  // ---------- 변환: 회전·크기는 잠시 떼고 재서 <g transform> 으로. 이동만 있는 변환은 그대로 둔다(잰 자리에 들어 있다) ----------
  function beginTransform(el, cs) {
    const none = { restore() {} };
    if (cs.transform === 'none' || cs.display === 'inline') return none;
    const m = new DOMMatrix(cs.transform);
    if (Math.abs(m.a - 1) < 1e-6 && Math.abs(m.b) < 1e-6 && Math.abs(m.c) < 1e-6 && Math.abs(m.d - 1) < 1e-6) return none;
    const prev = el.style.getPropertyValue('transform'), prio = el.style.getPropertyPriority('transform');
    const origin = cs.transformOrigin.split(' ').map(parseFloat);
    el.style.setProperty('transform', 'none', 'important');
    const r = el.getBoundingClientRect();
    const ox = r.left + (origin[0] || 0), oy = r.top + (origin[1] || 0);
    const full = new DOMMatrix().translate(ox, oy).multiply(m).translate(-ox, -oy);
    xformDepth++;
    return {
      attr: matrix(full, S),
      restore() { xformDepth--; if (prev) el.style.setProperty('transform', prev, prio); else el.style.removeProperty('transform'); },
    };
  }

  // ---------- 쌓임 맥락 ----------
  function parentIsFlexOrGrid(el) {
    const p = el.parentElement; if (!p) return false;
    const d = getComputedStyle(p).display;
    return /flex|grid/.test(d);
  }
  const hasZ = (el, cs) => cs.zIndex !== 'auto' && (cs.position !== 'static' || parentIsFlexOrGrid(el));
  const createsSC = (el, cs) => hasZ(el, cs) || cs.position === 'fixed' || cs.position === 'sticky' || parseFloat(cs.opacity) < 1
    || cs.transform !== 'none' || cs.filter !== 'none' || cs.isolation === 'isolate' || cs.mixBlendMode !== 'normal';

  // ---------- 이름 ----------
  function nameFor(el) {
    if (el.dataset && el.dataset.d2sPseudo) {
      const host = el.parentElement;
      for (const c of host.classList) if (PSEUDO_NAMES[c]) return PSEUDO_NAMES[c];
      if (host.parentElement) for (const c of host.parentElement.classList) if (PSEUDO_NAMES[c]) return PSEUDO_NAMES[c];
      return null;
    }
    if (el.id && NAMES['#' + el.id]) return NAMES['#' + el.id];
    if (el.classList.contains('scr') && el.id) return [`screen-${el.id}`, el.getAttribute('aria-label') || el.id.toUpperCase()];
    for (const c of el.classList) if (NAMES[c]) return NAMES[c];
    return null;
  }
  function finish(el, nm, attrs, kids, out) {
    if (!kids.length) return;
    const hasAttrs = Object.values(attrs).some((v) => v !== undefined);
    if (!nm && !hasAttrs && kids.length === 1) { out.push(kids[0]); return; }
    if (nm && !hasAttrs && kids.length === 1 && !kids[0].attrs.id) {
      const rest = { ...kids[0].attrs }; delete rest['data-name'];
      kids[0].attrs = { id: uid(nm[0]), 'data-name': nm[1], ...rest };
      out.push(kids[0]); return;
    }
    stats.group++;
    out.push({ tag: 'g', attrs: { ...(nm ? { id: uid(nm[0]), 'data-name': nm[1] } : {}), ...attrs }, kids });
  }

  // ---------- 상자: 그림자 · 배경 · 배경 그림 · 안쪽 그림자 · 테두리 ----------
  function sides(cs) {
    return ['Top', 'Right', 'Bottom', 'Left'].map((s) => {
      const st = cs[`border${s}Style`];
      const w = st === 'none' || st === 'hidden' ? 0 : parseFloat(cs[`border${s}Width`]) || 0;
      return { w, s: st, c: w ? filt(parseColor(cs[`border${s}Color`])) : null };
    });
  }
  function paintBox(el, cs, out) {
    if (cs.visibility !== 'visible' || cs.display === 'contents') return;
    const list = cs.display === 'inline' ? [...el.getClientRects()] : [el.getBoundingClientRect()];
    for (const r of list) paintBoxRect(el, cs, snap(R(r.left, r.top, r.width, r.height)), out);
    if (cs.outlineStyle !== 'none' && parseFloat(cs.outlineWidth) > 0) warn('outline 은 옮기지 않았다');
  }
  function paintBoxRect(el, cs, box, out) {
    const sd = sides(cs);
    const bg = filt(parseColor(cs.backgroundColor));
    const shadows = parseShadows(cs.boxShadow);
    const collapsed = cs.display === 'table-cell' && el.closest('table') && getComputedStyle(el.closest('table')).borderCollapse === 'collapse';
    const pad = R(box.x + sd[3].w, box.y + sd[0].w, box.w - sd[1].w - sd[3].w, box.h - sd[0].w - sd[2].w);
    const clipBox = (k) => (k === 'padding-box' ? pad : k === 'content-box'
      ? R(pad.x + parseFloat(cs.paddingLeft), pad.y + parseFloat(cs.paddingTop), pad.w - parseFloat(cs.paddingLeft) - parseFloat(cs.paddingRight), pad.h - parseFloat(cs.paddingTop) - parseFloat(cs.paddingBottom))
      : box);
    // 1. 바깥 그림자 (목록의 뒤쪽이 아래)
    for (const s of shadows.filter((x) => !x.inset).reverse()) {
      const c = filt(s.c); if (!c) continue;
      if (s.blur > 0) warn('흐린 그림자(blur)는 딱딱한 그림자로 바꿨다');
      const sr = R(box.x + s.dx - s.spread, box.y + s.dy - s.spread, box.w + 2 * s.spread, box.h + 2 * s.spread);
      push(out, bg && bg.a >= 1 && !collapsed ? rectNode(sr, c) : rectsNode(diff(sr, box), c));
    }
    const images = cs.backgroundImage !== 'none';
    const insets = shadows.filter((x) => x.inset);
    const bgClip = splitTop(cs.backgroundClip).pop() || 'border-box';
    const uni = sd.every((s) => s.w === sd[0].w && s.s === sd[0].s && sameColor(s.c, sd[0].c)) && sd[0].w > 0 && sd[0].s === 'solid' && sd[0].c;
    const uniRect = () => {
      const w = sd[0].w;
      return collapsed ? box : R(box.x + w / 2, box.y + w / 2, box.w - w, box.h - w);
    };
    // 2. 테두리가 네 변 같은 실선이면 칠과 선을 사각형 하나로 (Figma 에서 고치기 쉽게)
    if (uni && !images && !insets.length && bgClip === 'border-box') {
      const r = uniRect();
      if (r.w > 0 && r.h > 0) {
        stats.rect++;
        out.push({ tag: 'rect', attrs: { x: ns(r.x), y: ns(r.y), width: ns(r.w), height: ns(r.h), ...paint(bg), ...paint(sd[0].c, 'stroke'), 'stroke-width': ns(sd[0].w) } });
        return;
      }
    }
    if (bg) push(out, rectNode(clipBox(bgClip), bg));
    // 네 변이 불투명한 실선이면 테두리 밑에 깔리는 배경 무늬 조각은 그리지 않는다 (덮여서 안 보인다)
    const opaqueFrame = sd.every((s) => s.w > 0 && s.s === 'solid' && s.c && s.c.a >= 1);
    if (images) paintBgImages(cs, box, pad, (k) => (opaqueFrame && k === 'border-box' ? pad : clipBox(k)), out);
    // 3. 안쪽 그림자: 안쪽 칸에서, 옮기고 줄인 안쪽 칸을 뺀 영역
    for (const s of insets.reverse()) {
      const c = filt(s.c); if (!c) continue;
      if (s.blur > 0) warn('흐린 안쪽 그림자(blur)는 딱딱한 그림자로 바꿨다');
      const inner = inter(pad, R(pad.x + s.dx + s.spread, pad.y + s.dy + s.spread, pad.w - 2 * s.spread, pad.h - 2 * s.spread));
      push(out, rectsNode(inner ? diff(pad, inner) : [pad], c));
    }
    // 4. 테두리 (네 변 같은 실선이면 선만 있는 사각형 하나)
    if (uni) {
      const r = uniRect();
      if (r.w > 0 && r.h > 0) {
        stats.rect++;
        out.push({ tag: 'rect', attrs: { x: ns(r.x), y: ns(r.y), width: ns(r.w), height: ns(r.h), fill: 'none', ...paint(sd[0].c, 'stroke'), 'stroke-width': ns(sd[0].w) } });
        return;
      }
    }
    if (collapsed) { paintCollapsed(box, sd, out); return; }
    paintBorders(box, sd, out);
  }
  // 변 i 의 띠: t0·t1 = 테두리 두께에서의 바깥·안쪽 비율 (실선 0~1, 이중선 0~⅓·⅔~1)
  function sidePoly(box, sd, i, t0, t1) {
    const { x, y, w, h } = box, [bt, br, bb, bl] = sd.map((s) => s.w);
    const P = (px, py) => ({ x: px, y: py });
    if (i === 0) return [P(x + bl * t0, y + bt * t0), P(x + w - br * t0, y + bt * t0), P(x + w - br * t1, y + bt * t1), P(x + bl * t1, y + bt * t1)];
    if (i === 1) return [P(x + w - br * t0, y + bt * t0), P(x + w - br * t0, y + h - bb * t0), P(x + w - br * t1, y + h - bb * t1), P(x + w - br * t1, y + bt * t1)];
    if (i === 2) return [P(x + bl * t0, y + h - bb * t0), P(x + w - br * t0, y + h - bb * t0), P(x + w - br * t1, y + h - bb * t1), P(x + bl * t1, y + h - bb * t1)];
    return [P(x + bl * t0, y + bt * t0), P(x + bl * t0, y + h - bb * t0), P(x + bl * t1, y + h - bb * t1), P(x + bl * t1, y + bt * t1)];
  }
  function paintBorders(box, sd, out) {
    for (let i = 0; i < 4; i++) {
      const s = sd[i];
      if (!s.w || !s.c) continue;
      if (s.s === 'dotted' || s.s === 'dashed') { push(out, dashLine(box, sd, i)); continue; }
      if (s.s === 'double' && s.w >= 3) {
        push(out, polyNode(sidePoly(box, sd, i, 0, 1 / 3), s.c));
        push(out, polyNode(sidePoly(box, sd, i, 2 / 3, 1), s.c));
        continue;
      }
      if (s.s !== 'solid' && s.s !== 'double') warn(`테두리 모양 ${s.s} 는 실선으로 바꿨다`);
      push(out, polyNode(sidePoly(box, sd, i, 0, 1), s.c));
    }
  }
  // 점선·끊은 선: 변 가운데 줄에 선 하나 (Chrome 처럼 양 끝에 점이 오게 간격을 맞춘다)
  function dashLine(box, sd, i) {
    const s = sd[i], w = s.w, { x, y } = box;
    const horiz = i === 0 || i === 2;
    const L = horiz ? box.w : box.h;
    const c = horiz ? (i === 0 ? y + w / 2 : y + box.h - w / 2) : (i === 3 ? x + w / 2 : x + box.w - w / 2);
    // 점선은 Chrome 처럼 네모 점(두께×두께), 끊은 선은 두께의 2배 길이 — 양 끝에 점·선이 오도록 간격을 늘리거나 줄인다
    const dash = s.s === 'dotted' ? w : Math.min(L, 2 * w);
    const k = Math.max(1, Math.round((L + w) / (dash + w)));
    const gap = k > 1 ? (L - k * dash) / (k - 1) : L;
    stats.line++;
    const [x1, y1, x2, y2] = horiz ? [x, c, x + L, c] : [c, y, c, y + L];
    return { tag: 'line', attrs: { x1: ns(x1), y1: ns(y1), x2: ns(x2), y2: ns(y2), ...paint(s.c, 'stroke'), 'stroke-width': ns(w),
      'stroke-dasharray': `${ns(dash)} ${ns(Math.max(0.01, gap))}` } };
  }
  // 겹친 표(border-collapse)의 칸 테두리: 칸 경계선 가운데에 걸친다
  function paintCollapsed(box, sd, out) {
    const { x, y, w, h } = box;
    const segs = [[x, y, x + w, y], [x + w, y, x + w, y + h], [x, y + h, x + w, y + h], [x, y, x, y + h]];
    sd.forEach((s, i) => {
      if (!s.w || !s.c) return;
      const [x1, y1, x2, y2] = segs[i];
      const horiz = i % 2 === 0;
      push(out, rectNode(horiz ? R(x1 - s.w / 2, y1 - s.w / 2, x2 - x1 + s.w, s.w) : R(x1 - s.w / 2, y1 - s.w / 2, s.w, y2 - y1 + s.w), s.c));
    });
  }

  // ---------- 배경 그림 (linear-gradient 계열) ----------
  function paintBgImages(cs, box, pad, clipBox, out) {
    const imgs = splitTop(cs.backgroundImage), px = splitTop(cs.backgroundPositionX), py = splitTop(cs.backgroundPositionY);
    const sizes = splitTop(cs.backgroundSize), reps = splitTop(cs.backgroundRepeat), origins = splitTop(cs.backgroundOrigin), clips = splitTop(cs.backgroundClip);
    const at = (arr, i, d) => (arr.length ? arr[i % arr.length] : d);
    for (let i = imgs.length - 1; i >= 0; i--) {
      const src = imgs[i];
      if (src === 'none') continue;
      const org = at(origins, i, 'padding-box');
      const area = org === 'border-box' ? box : org === 'content-box' ? clipBox('content-box') : pad;
      const clip = clipBox(at(clips, i, 'border-box'));
      const [tw, th] = bgSize(at(sizes, i, 'auto'), area);
      if (!(tw > 0 && th > 0)) continue;
      const tx = area.x + bgPos(at(px, i, '0%'), area.w - tw, 'left', 'right');
      const ty = area.y + bgPos(at(py, i, '0%'), area.h - th, 'top', 'bottom');
      const rep = splitTop(at(reps, i, 'repeat'), ' ');
      const rx = rep[0] === 'repeat' || rep[0] === 'repeat-x' || rep[0] === 'space' || rep[0] === 'round';
      const ry = rep[0] === 'repeat-y' || (rep.length > 1 ? rep[1] === 'repeat' : rep[0] === 'repeat' || rep[0] === 'space' || rep[0] === 'round');
      const xs = rx ? starts(tx, tw, clip.x, clip.x + clip.w) : [tx];
      const ys = ry ? starts(ty, th, clip.y, clip.y + clip.h) : [ty];
      if (xs.length * ys.length > 400) { warn('배경 무늬 칸이 너무 많아 일부만 옮겼다'); }
      let count = 0;
      for (const yy of ys) for (const xx of xs) { if (count++ > 400) break; paintGradient(src, R(xx, yy, tw, th), clip, out); }
    }
  }
  function starts(t, size, lo, hi) {
    const out = []; let s = t - Math.ceil((t - lo) / size) * size;
    for (; s < hi && out.length < 500; s += size) out.push(s);
    return out;
  }
  function bgSize(s, area) {
    if (s === 'cover' || s === 'contain' || s === 'auto' || s === 'auto auto') return [area.w, area.h];
    const t = splitTop(s, ' ');
    const w = t[0] === 'auto' ? area.w : len(t[0], area.w);
    const h = !t[1] || t[1] === 'auto' ? area.h : len(t[1], area.h);
    return [w, h];
  }
  function bgPos(s, free, lo, hi) {
    const t = splitTop(s, ' ');
    const kw = { [lo]: 0, center: 0.5, [hi]: 1 };
    if (t.length === 1) return t[0] in kw ? kw[t[0]] * free : len(t[0], free);
    const off = len(t[1], free);
    return t[0] === hi ? free - off : t[0] === 'center' ? free / 2 + off : off;
  }
  function gradAngle(tok, tile) {
    let m;
    if ((m = tok.match(/^(-?[\d.]+)(deg|rad|turn|grad)$/))) {
      const v = parseFloat(m[1]);
      return m[2] === 'deg' ? (v * Math.PI) / 180 : m[2] === 'rad' ? v : m[2] === 'turn' ? v * 2 * Math.PI : (v * Math.PI) / 200;
    }
    const w = tok.replace(/^to\s+/, '').split(/\s+/);
    const sx = w.includes('right') ? 1 : w.includes('left') ? -1 : 0, sy = w.includes('bottom') ? 1 : w.includes('top') ? -1 : 0;
    if (sx && sy) return Math.atan2(sx * tile.h, -sy * tile.w);
    return sx ? (sx > 0 ? Math.PI / 2 : -Math.PI / 2) : sy > 0 ? Math.PI : 0;
  }
  function paintGradient(src, tile, clip, out) {
    const m = src.match(/^(repeating-)?linear-gradient\((.*)\)$/s);
    if (!m) { warn(`옮기지 못한 배경 그림: ${src.slice(0, 48)}`); return; }
    const repeating = !!m[1];
    const args = splitTop(m[2]);
    let ang = Math.PI;
    if (/^to\s|^-?[\d.]+(deg|rad|turn|grad)$/.test(args[0])) ang = gradAngle(args.shift(), tile);
    const dir = { x: Math.sin(ang), y: -Math.cos(ang) };
    const L = Math.abs(tile.w * dir.x) + Math.abs(tile.h * dir.y);
    const start = { x: tile.x + tile.w / 2 - (dir.x * L) / 2, y: tile.y + tile.h / 2 - (dir.y * L) / 2 };
    const stops = [];
    for (const a of args) {
      const toks = splitTop(a, ' ');
      let ctok = null; const pos = [];
      for (const t of toks) { if (ctok === null && !/^-?[\d.]|^calc\(/.test(t)) ctok = t; else pos.push(t); }
      const c = filt(parseColor(ctok));
      if (!pos.length) stops.push({ c, p: null });
      for (const p of pos) stops.push({ c, p: len(p, L) });
    }
    if (stops.length < 2) return;
    if (stops[0].p === null) stops[0].p = 0;
    if (stops[stops.length - 1].p === null) stops[stops.length - 1].p = L;
    let maxP = -Infinity;
    for (const s of stops) if (s.p !== null) { s.p = Math.max(s.p, maxP); maxP = s.p; }
    for (let i = 1; i < stops.length; i++) {
      if (stops[i].p !== null) continue;
      let j = i; while (stops[j].p === null) j++;
      const a = stops[i - 1].p, b = stops[j].p;
      for (let k = i; k < j; k++) stops[k].p = a + ((b - a) * (k - i + 1)) / (j - i + 1);
    }
    const tileClip = inter(tile, clip); if (!tileClip) return;
    const hard = stops.every((s, i) => i === 0 || sameColor(s.c, stops[i - 1].c) || Math.abs(s.p - stops[i - 1].p) < 0.01);
    if (!hard) {
      warn('부드러운 그라디언트는 <linearGradient> 로 옮겼다');
      const id = `grad-${++defNo}`;
      const p0 = stops[0].p, p1 = stops[stops.length - 1].p, span = Math.max(0.01, p1 - p0);
      defs.push({ tag: 'linearGradient', attrs: { id, gradientUnits: 'userSpaceOnUse', spreadMethod: repeating ? 'repeat' : 'pad',
        x1: ns(start.x + dir.x * (repeating ? p0 : 0)), y1: ns(start.y + dir.y * (repeating ? p0 : 0)),
        x2: ns(start.x + dir.x * (repeating ? p1 : L)), y2: ns(start.y + dir.y * (repeating ? p1 : L)) },
        kids: stops.map((s) => ({ tag: 'stop', attrs: { offset: n(repeating ? (s.p - p0) / span : s.p / Math.max(0.01, L)), 'stop-color': s.c ? hex(s.c) : '#000000', 'stop-opacity': s.c ? (s.c.a < 1 ? n(s.c.a) : undefined) : '0' } })) });
      stats.rect++;
      out.push({ tag: 'rect', attrs: { x: ns(tileClip.x), y: ns(tileClip.y), width: ns(tileClip.w), height: ns(tileClip.h), fill: `url(#${id})` } });
      return;
    }
    // 끊긴 색 띠 → [a, b, 색] 조각
    const pattern = [];
    for (let i = 0; i + 1 < stops.length; i++) if (sameColor(stops[i].c, stops[i + 1].c) && stops[i + 1].p > stops[i].p) pattern.push([stops[i].p, stops[i + 1].p, stops[i].c]);
    let segs = [];
    if (repeating) {
      const p0 = stops[0].p, per = stops[stops.length - 1].p - p0;
      if (per <= 0.01) segs.push([0, L, stops[stops.length - 1].c]);
      else for (let k = Math.floor((0 - p0) / per) - 1; p0 + k * per < L; k++) for (const [a, b, c] of pattern) segs.push([a + k * per, b + k * per, c]);
    } else {
      segs.push([-Infinity, stops[0].p, stops[0].c], ...pattern, [stops[stops.length - 1].p, Infinity, stops[stops.length - 1].c]);
    }
    segs = segs.map(([a, b, c]) => [Math.max(0, a), Math.min(L, b), c]).filter(([a, b, c]) => b - a > 0.01 && c);
    const merged = [];
    for (const s of segs) { const q = merged[merged.length - 1]; if (q && sameColor(q[2], s[2]) && Math.abs(q[1] - s[0]) < 0.01) q[1] = s[1]; else merged.push(s.slice()); }
    const d0 = dir.x * start.x + dir.y * start.y;
    for (const [a, b, c] of merged) {
      let poly = rectPoly(tileClip);
      poly = clipHalf(poly, dir.x, dir.y, d0 + a);
      poly = clipHalf(poly, -dir.x, -dir.y, -(d0 + b));
      push(out, polyNode(poly, c));
    }
  }

  // ---------- 도트 그림 (canvas) → 정수배로 키운 PNG ----------
  function contentBox(el, cs) {
    const r = el.getBoundingClientRect();
    const l = parseFloat(cs.borderLeftWidth) + parseFloat(cs.paddingLeft), t = parseFloat(cs.borderTopWidth) + parseFloat(cs.paddingTop);
    const rr = parseFloat(cs.borderRightWidth) + parseFloat(cs.paddingRight), bb = parseFloat(cs.borderBottomWidth) + parseFloat(cs.paddingBottom);
    return snap(R(r.left + l, r.top + t, r.width - l - rr, r.height - t - bb));
  }
  // 캔버스가 b×b 같은 색 칸으로만 이뤄졌으면(정수배로 키워 그린 도트) 칸 하나를 1px 로 줄인 캔버스. 아니면 그대로
  function dotBase(el) {
    const w = el.width, h = el.height;
    const ctx = el.getContext('2d');
    if (!ctx) return el;
    const px = new Uint32Array(ctx.getImageData(0, 0, w, h).data.buffer);
    const gcd = (a, b) => (b ? gcd(b, a % b) : a);
    const g = gcd(w, h);
    const uniform = (b) => {
      for (let y = 0; y < h; y++) {
        const row = y * w, top = (y - (y % b)) * w;
        for (let x = 0; x < w; x++) if (px[row + x] !== px[top + x - (x % b)]) return false;
      }
      return true;
    };
    for (let b = Math.min(g, 24); b >= 2; b--) {
      if (g % b || !uniform(b)) continue;
      const base = document.createElement('canvas'); base.width = w / b; base.height = h / b;
      const bx = base.getContext('2d'), img = bx.createImageData(base.width, base.height);
      const dst = new Uint32Array(img.data.buffer);
      for (let y = 0; y < base.height; y++) for (let x = 0; x < base.width; x++) dst[y * base.width + x] = px[y * b * w + x * b];
      bx.putImageData(img, 0, 0);
      return base;
    }
    return el;
  }
  function paintCanvas(el, cs, out) {
    if (cs.visibility !== 'visible' || !el.width || !el.height) return;
    const r = contentBox(el, cs);
    if (r.w <= 0 || r.h <= 0) return;
    if (cs.objectFit && cs.objectFit !== 'fill') warn(`canvas object-fit ${cs.objectFit} 는 fill 로 옮겼다`);
    // 출력 크기가 캔버스보다 작으면(배율 < 1) 도트 1칸 = 1px 원본으로 되돌린 뒤 정수배로 키운다 — 흐리게 줄이지 않는다
    const tw = r.w * S, th = r.h * S;
    const base = tw < el.width - 0.01 || th < el.height - 0.01 ? dotBase(el) : el;
    const kx = tw / base.width, ky = th / base.height;
    const k = Math.max(1, Math.round(Math.max(kx, ky)));
    if (Math.abs(kx - Math.round(kx)) > 0.01 || Math.abs(ky - Math.round(ky)) > 0.01 || kx < 0.99) warn('정수배가 아닌 크기로 그려진 canvas 가 있다 (가까운 정수배 PNG 를 줄여 넣었다)');
    const fs = filterString();
    let src = base;
    if (k !== 1 || fs) {
      src = document.createElement('canvas'); src.width = base.width * k; src.height = base.height * k;
      const x = src.getContext('2d'); x.imageSmoothingEnabled = false;
      if (fs) x.filter = fs;
      x.drawImage(base, 0, 0, src.width, src.height);
    }
    stats.image++;
    out.push({ tag: 'image', attrs: { x: ns(r.x), y: ns(r.y), width: ns(r.w), height: ns(r.h), preserveAspectRatio: 'none', 'xlink:href': src.toDataURL('image/png') } });
  }

  // ---------- 안에 든 <svg>: 계산된 칠·선을 속성으로 옮긴다 ----------
  const SHAPES = new Set(['path', 'rect', 'circle', 'ellipse', 'line', 'polyline', 'polygon']);
  const GEOM = { path: ['d'], rect: ['x', 'y', 'width', 'height', 'rx', 'ry'], circle: ['cx', 'cy', 'r'], ellipse: ['cx', 'cy', 'rx', 'ry'],
    line: ['x1', 'y1', 'x2', 'y2'], polyline: ['points'], polygon: ['points'], g: [] };
  function cloneSvgKids(src, out) {
    for (const ch of src.children) {
      const tag = ch.tagName.toLowerCase();
      const cs = getComputedStyle(ch);
      if (cs.display === 'none' || ch.hasAttribute('hidden')) continue;
      if (!(tag in GEOM)) { if (tag !== 'title' && tag !== 'desc' && tag !== 'defs') warn(`안에 든 svg 의 <${tag}> 는 옮기지 않았다`); continue; }
      const attrs = {};
      for (const a of GEOM[tag]) if (ch.hasAttribute(a)) attrs[a] = ch.getAttribute(a);
      if (ch.hasAttribute('transform')) attrs.transform = ch.getAttribute('transform');
      const op = parseFloat(cs.opacity); if (op < 1) attrs.opacity = n(op);
      if (tag === 'g') {
        const kids = []; cloneSvgKids(ch, kids);
        if (kids.length) out.push({ tag: 'g', attrs, kids });
        continue;
      }
      if (cs.visibility !== 'visible') continue;
      if (tag !== 'line') Object.assign(attrs, paint(filt(parseColor(cs.fill))));
      const sc = filt(parseColor(cs.stroke));
      if (sc && parseFloat(cs.strokeWidth) > 0) {
        Object.assign(attrs, paint(sc, 'stroke'), { 'stroke-width': n(parseFloat(cs.strokeWidth)) });
        if (cs.strokeDasharray && cs.strokeDasharray !== 'none') attrs['stroke-dasharray'] = cs.strokeDasharray.replace(/px/g, '').replace(/,\s*/g, ' ');
        if (cs.strokeLinecap !== 'butt') attrs['stroke-linecap'] = cs.strokeLinecap;
        if (cs.strokeLinejoin !== 'miter') attrs['stroke-linejoin'] = cs.strokeLinejoin;
      }
      if (cs.fillRule === 'evenodd') attrs['fill-rule'] = 'evenodd';
      if (SHAPES.has(tag)) stats.path++;
      out.push({ tag, attrs });
    }
  }
  function paintSvg(el, cs, out) {
    if (cs.visibility !== 'visible') return;
    const r = contentBox(el, cs);
    const vb = el.viewBox && el.viewBox.baseVal;
    let a = 1, d = 1, e = r.x, f = r.y;
    if (vb && vb.width > 0 && vb.height > 0) {
      const sx = r.w / vb.width, sy = r.h / vb.height;
      const par = (el.getAttribute('preserveAspectRatio') || 'xMidYMid meet').trim();
      if (par.startsWith('none')) { a = sx; d = sy; }
      else { a = d = par.endsWith('slice') ? Math.max(sx, sy) : Math.min(sx, sy); }
      e = r.x + (r.w - vb.width * a) / 2 - vb.x * a; f = r.y + (r.h - vb.height * d) / 2 - vb.y * d;
    }
    const kids = []; cloneSvgKids(el, kids);
    if (!kids.length) return;
    stats.svg++;
    // 안쪽 모양은 그 svg 의 viewBox 단위 그대로 두므로 배율을 크기·이동 모두에 곱한다
    out.push({ tag: 'g', attrs: { transform: matrix({ a: a * S, b: 0, c: 0, d: d * S, e: e * S, f: f * S }) }, kids });
  }

  // ---------- 글자 ----------
  const measure = document.createElement('canvas').getContext('2d');
  const rangeCache = new Map();
  const faceList = [...document.fonts];
  const famKey = (f) => f.replace(/^["']|["']$/g, '');
  function rangesFor(fam) {
    if (rangeCache.has(fam)) return rangeCache.get(fam);
    let out = null;
    if (cmaps[fam]) out = cmaps[fam];
    else {
      const faces = faceList.filter((f) => famKey(f.family) === fam && f.status !== 'error');
      if (faces.length) out = faces.flatMap((f) => parseRanges(f.unicodeRange || 'U+0-10FFFF'));
    }
    rangeCache.set(fam, out);
    return out;
  }
  const isLoaded = (fam) => faceList.some((f) => famKey(f.family) === fam && f.status === 'loaded');
  const covers = (rng, cp) => rng.some(([lo, hi]) => cp >= lo && cp <= hi);
  const families = (s) => splitTop(s).map(famKey);
  function mainFamily(fams) {
    for (const f of fams) { if (GENERIC.has(f)) break; if (rangesFor(f) && isLoaded(f)) return f; }
    return fams[0];
  }
  function famFor(cp, fams, main) {
    for (const f of fams) {
      if (GENERIC.has(f)) break;
      const rng = rangesFor(f);
      if (!rng || !isLoaded(f)) continue;
      if (covers(rng, cp)) return f;
    }
    return main;
  }
  const outFam = (f) => familyMap[f] || f;
  // 로컬 글꼴의 실제 굵기 (티몬 몬소리체는 Black 900 한 벌 — Figma 가 Regular 를 찾지 않게)
  const weights = opts.weights || {};
  const weightOf = (f, css) => String(weights[f] || css);
  const famAttr = (f) => (/^[A-Za-z][A-Za-z0-9 ]*$/.test(f) ? f : `'${f.replace(/'/g, '')}'`);

  function paintText(tn, out) {
    const p = tn.parentElement; if (!p) return;
    const cs = getComputedStyle(p);
    if (cs.visibility !== 'visible' || !tn.data.trim()) return;
    const color = filt(parseColor(cs.color));
    if (!color) return;
    const fams = families(cs.fontFamily);
    const main = mainFamily(fams);
    const size = parseFloat(cs.fontSize), weight = cs.fontWeight, style = cs.fontStyle;
    const ls = cs.letterSpacing === 'normal' ? 0 : parseFloat(cs.letterSpacing) || 0;
    measure.font = `${style} ${weight} ${size}px ${cs.fontFamily}`;
    const mm = measure.measureText('Hg가');
    const asc = mm.fontBoundingBoxAscent, desc = mm.fontBoundingBoxDescent;
    // 글자마다 자리를 재서 줄로 묶는다 (접힌 공백은 폭이 0 이라 빠진다)
    const range = document.createRange();
    const lines = [];
    let cur = null;
    for (let i = 0; i < tn.data.length;) {
      const cp = tn.data.codePointAt(i), step = cp > 0xffff ? 2 : 1;
      range.setStart(tn, i); range.setEnd(tn, i + step);
      i += step;
      let rr = null;
      for (const q of range.getClientRects()) if (q.width > 0.01) { rr = q; break; }
      if (!rr) continue;
      const ch = /\s/.test(String.fromCodePoint(cp)) ? ' ' : String.fromCodePoint(cp);
      if (!cur || Math.abs(rr.top - cur.top) > size * 0.5) { cur = { top: rr.top, chars: [] }; lines.push(cur); }
      cur.chars.push({ ch, cp: ch === ' ' ? 32 : cp, x: rr.left, top: rr.top, h: rr.height });
    }
    if (!lines.length) return;
    // 줄마다 기준선과, 글꼴이 같은 글자끼리 묶은 조각(시작 x 는 그 조각 첫 글자의 실제 자리)
    const rows = [];
    for (const ln of lines) {
      while (ln.chars.length && ln.chars[0].ch === ' ') ln.chars.shift();
      while (ln.chars.length && ln.chars[ln.chars.length - 1].ch === ' ') ln.chars.pop();
      if (!ln.chars.length) continue;
      // 기준선: 글자 상자 위 + 글꼴 위 높이 (Chrome 은 위·아래 높이를 정수로 반올림해 줄에 놓는다). 글자마다 구해 가운데값
      const h0 = Math.round(asc) + Math.round(desc);
      const bases = ln.chars.map((c) => (Math.abs(c.h - h0) < 1.5 ? c.top + Math.round(asc) : c.top + (c.h * asc) / (asc + desc))).sort((a, b) => a - b);
      const base = bases[Math.floor(bases.length / 2)];
      const runs = [];
      for (const c of ln.chars) {
        const last = runs[runs.length - 1];
        const fam = c.ch === ' ' && last ? last.fam : famFor(c.cp, fams, main);
        if (last && last.fam === fam) last.t += c.ch; else runs.push({ fam, t: c.ch, x: c.x });
      }
      rows.push({ base, runs });
    }
    if (!rows.length) return;
    const textNode = (fam, kids) => {
      const w = weightOf(fam, weight);
      fontsUsed.add(`${outFam(fam)} ${w}`);
      stats.text++;
      return { tag: 'text', attrs: { 'font-family': famAttr(outFam(fam)), 'font-size': ns(size), 'font-weight': w === '400' ? undefined : w,
        'font-style': style === 'normal' ? undefined : style, 'letter-spacing': ls ? ns(ls) : undefined, ...paint(color), 'xml:space': 'preserve' }, kids };
    };
    // Figma 는 한 <text> 안의 tspan 글꼴을 첫 글꼴로 합쳐 버린다 → 한 줄에 글꼴이 섞이면 글꼴 조각마다 <text> 를 따로 둔다
    const fam0 = rows[0].runs[0].fam;
    const single = rows.every((r) => r.runs.length === 1 && r.runs[0].fam === fam0);
    const texts = single
      ? [textNode(fam0, rows.map((r) => ({ tag: 'tspan', attrs: { x: ns(r.runs[0].x), y: ns(r.base) }, text: r.runs[0].t })))]
      : rows.flatMap((r) => r.runs.map((run) => textNode(run.fam, [{ tag: 'tspan', attrs: { x: ns(run.x), y: ns(r.base) }, text: run.t }])));
    // 여러 줄 글자는 Figma 에서 줄마다 레이어가 되고 묶음이 생긴다 — 그 묶음 이름을 글자 내용으로
    const whole = rows.map((r) => r.runs.map((run) => run.t).join('')).join(' ');
    const label = whole.length > 40 ? whole.slice(0, 39) + '…' : whole;
    if (single && rows.length > 1) texts[0].attrs['data-name'] = label;
    // 글자 그림자: 같은 색·흐림 없는 4방향 이상이면 외곽선 한 벌, 아니면 그림자마다 옮긴 한 벌
    const sh = parseShadows(cs.textShadow).filter((s) => s.c);
    if (!sh.length) {
      if (texts.length === 1) out.push(texts[0]);
      else { stats.group++; out.push({ tag: 'g', attrs: { 'data-name': label }, kids: texts }); }
      return;
    }
    const ring = sh.length >= 4 && sh.every((s) => sameColor(s.c, sh[0].c) && !s.blur);
    const copies = [];
    // tspan 의 x·y 는 이미 배율을 곱한 값 — 그림자 거리도 곱해 더한다
    const copyKids = (t, dx, dy) => t.kids.map((k) => ({ ...k, attrs: { ...k.attrs, x: n(+k.attrs.x + dx * S), y: n(+k.attrs.y + dy * S) } }));
    if (ring) {
      const r = Math.max(...sh.map((s) => Math.max(Math.abs(s.dx), Math.abs(s.dy))));
      const c = filt(sh[0].c);
      for (const t of texts) copies.push({ tag: 'text', attrs: { ...t.attrs, 'data-name': undefined, ...paint(c), ...paint(c, 'stroke'), 'stroke-width': ns(2 * r), 'stroke-linejoin': 'miter' }, kids: copyKids(t, 0, 0) });
    } else {
      for (const s of sh.slice().reverse()) {
        if (s.blur) warn('흐린 글자 그림자는 딱딱하게 옮겼다');
        const c = filt(s.c);
        for (const t of texts) copies.push({ tag: 'text', attrs: { ...t.attrs, 'data-name': undefined, ...paint(c) }, kids: copyKids(t, s.dx, s.dy) });
      }
    }
    stats.group++;
    out.push({ tag: 'g', attrs: { 'data-name': `외곽선 글자 · ${label}` }, kids: [...copies, ...texts] });
  }

  // ---------- 나무 걷기 ----------
  function paintChildren(el, out) {
    for (const ch of el.childNodes) {
      if (ch.nodeType === 3) { paintText(ch, out); continue; }
      if (ch.nodeType !== 1 || SKIP.has(ch.tagName)) continue;
      if (ch.namespaceURI === SVGNS && ch.tagName.toLowerCase() !== 'svg') continue;
      const cs = getComputedStyle(ch);
      if (cs.display === 'none') continue;
      if (hasZ(ch, cs)) { curSC.push({ el: ch, z: parseInt(cs.zIndex, 10) || 0, order: curSC.length }); continue; }
      paintElement(ch, cs, out);
    }
  }
  function paintElement(el, cs, out) {
    if (cs.display === 'contents') { paintChildren(el, out); return; }
    if (parseFloat(cs.opacity) <= 0.001) return;
    if (cs.display === 'list-item' && cs.listStyleType !== 'none') warn('목록 표시(::marker)는 옮기지 않았다');
    if (parseFloat(cs.borderTopLeftRadius) > 0 || parseFloat(cs.borderBottomRightRadius) > 0) warn('둥근 모서리는 각진 모서리로 옮겼다');
    const tf = beginTransform(el, cs);
    const myFilters = parseFilter(cs.filter);
    filters.push(myFilters);
    const sc = createsSC(el, cs);
    const prevSC = curSC;
    const mine = [];
    if (sc) curSC = mine;
    const kids = [];
    paintBox(el, cs, kids);
    const boxCount = kids.length;
    const tag = el.tagName.toUpperCase();
    if (tag === 'CANVAS') paintCanvas(el, cs, kids);
    else if (el.namespaceURI === SVGNS) paintSvg(el, cs, kids);
    else if (tag === 'IMG') warn('<img> 는 옮기지 않았다');
    else {
      const ox = cs.overflowX, oy = cs.overflowY;
      const clips = (ox !== 'visible' || oy !== 'visible') && (el.scrollWidth > el.clientWidth + 1 || el.scrollHeight > el.clientHeight + 1);
      const inner = clips ? [] : kids;
      paintChildren(el, inner);
      if (clips && inner.length) {
        const r = el.getBoundingClientRect(), sd = sides(cs);
        const id = `clip-${++defNo}`;
        defs.push({ tag: 'clipPath', attrs: { id }, kids: [{ tag: 'rect', attrs: { x: ns(r.left + sd[3].w), y: ns(r.top + sd[0].w), width: ns(el.clientWidth), height: ns(el.clientHeight) } }] });
        kids.push({ tag: 'g', attrs: { 'clip-path': `url(#${id})`, 'data-name': '넘치는 부분 가림' }, kids: inner });
      }
    }
    if (sc) {
      const items = mine.slice().sort((a, b) => a.z - b.z || a.order - b.order);
      const neg = [], pos = [];
      for (const it of items) paintElement(it.el, getComputedStyle(it.el), it.z < 0 ? neg : pos);
      kids.splice(boxCount, 0, ...neg);
      kids.push(...pos);
      curSC = prevSC;
    }
    filters.pop();
    const op = parseFloat(cs.opacity);
    const attrs = { transform: tf.attr, opacity: op < 1 ? n(op) : undefined };
    tf.restore();
    finish(el, nameFor(el), attrs, kids, out);
  }

  // ---------- ::before · ::after 를 잠시 진짜 span 으로 ----------
  function materializePseudos() {
    const made = [], hosts = [];
    const style = document.createElement('style');
    style.textContent = '.d2s-nopseudo::before, .d2s-nopseudo::after { content: none !important; }';
    const todo = [];
    for (const el of document.body.querySelectorAll('*')) {
      if (el.closest('svg') || SKIP.has(el.tagName)) continue;
      for (const which of ['before', 'after']) {
        const ps = getComputedStyle(el, `::${which}`);
        const content = ps.content;
        if (!content || content === 'none' || content === 'normal' || ps.display === 'none') continue;
        const span = document.createElement('span');
        span.dataset.d2sPseudo = which;
        for (let i = 0; i < ps.length; i++) { const prop = ps[i]; if (prop !== 'content') span.style.setProperty(prop, ps.getPropertyValue(prop)); }
        const strs = content.match(/"((?:[^"\\]|\\.)*)"/g);
        span.textContent = strs ? strs.map((s) => s.slice(1, -1).replace(/\\(.)/g, '$1')).join('') : '';
        if (/url\(|counter|attr\(/.test(content)) warn(`::${which} 의 content 일부(${content.slice(0, 30)})는 옮기지 않았다`);
        todo.push({ el, which, span });
      }
    }
    for (const { el, which, span } of todo) {
      if (which === 'before') el.insertBefore(span, el.firstChild); else el.appendChild(span);
      made.push(span);
      if (!el.classList.contains('d2s-nopseudo')) { el.classList.add('d2s-nopseudo'); hosts.push(el); }
    }
    document.head.appendChild(style);
    return () => { for (const s of made) s.remove(); for (const h of hosts) h.classList.remove('d2s-nopseudo'); style.remove(); };
  }

  // ---------- 쓰기 ----------
  function ser(nd, depth) {
    const pad = ' '.repeat(depth);
    let s = `${pad}<${nd.tag}`;
    for (const [k, v] of Object.entries(nd.attrs || {})) if (v !== undefined && v !== null && v !== '') s += ` ${k}="${escAttr(String(v))}"`;
    if (nd.tag === 'text' || nd.tag === 'title') {
      const body = nd.text !== undefined ? escText(nd.text) : nd.kids.map((k) => {
        let t = `<${k.tag}`;
        for (const [a, v] of Object.entries(k.attrs || {})) if (v !== undefined && v !== '') t += ` ${a}="${escAttr(String(v))}"`;
        return `${t}>${escText(k.text)}</${k.tag}>`;
      }).join('');
      return `${s}>${body}</${nd.tag}>`;
    }
    if (!nd.kids || !nd.kids.length) return `${s}/>`;
    return `${s}>\n${nd.kids.map((k) => ser(k, depth + 1)).join('\n')}\n${pad}</${nd.tag}>`;
  }

  const restorePseudos = materializePseudos();
  try {
    const top = [];
    const rootCs = getComputedStyle(document.documentElement), bodyCs = getComputedStyle(document.body);
    const bg = filt(parseColor(rootCs.backgroundColor)) || filt(parseColor(bodyCs.backgroundColor));
    if (bg) { stats.rect++; top.push({ tag: 'rect', attrs: { id: 'background', 'data-name': '바탕', x: 0, y: 0, width: ns(W), height: ns(H), ...paint(bg) } }); }
    curSC = [];
    paintChildren(document.body, top);
    const items = curSC.slice().sort((a, b) => a.z - b.z || a.order - b.order);
    for (const it of items) paintElement(it.el, getComputedStyle(it.el), top);
    const root = { tag: 'svg', attrs: { xmlns: SVGNS, 'xmlns:xlink': XLINK, width: ns(W), height: ns(H), viewBox: `0 0 ${ns(W)} ${ns(H)}` }, kids: [] };
    if (opts.title) root.kids.push({ tag: 'title', attrs: {}, text: opts.title });
    if (defs.length) root.kids.push({ tag: 'defs', attrs: {}, kids: defs });
    root.kids.push(...top);
    const svg = '<?xml version="1.0" encoding="UTF-8"?>\n' + ser(root, 0) + '\n';
    return { svg, warnings: [...warnings], stats, fonts: [...fontsUsed] };
  } finally {
    restorePseudos();
  }
}

window.__dom2svg = { run };
})();
