(function () {
  'use strict';
  const $ = (s, r = document) => r.querySelector(s);
  const wp = () => $('#wp');
  const role = () => (wp() ? wp().dataset.role : '');
  const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

  // ---------- toast ----------
  function toast(msg, tone) {
    const t = document.createElement('div');
    t.className = 'toast ' + (tone || 'ok');
    t.textContent = msg;
    $('#toasts').appendChild(t);
    setTimeout(() => t.classList.add('hide'), 3800);
    setTimeout(() => t.remove(), 4300);
  }

  // ---------- modal ----------
  function closeModal() { const m = $('#modal'); if (m) m.remove(); }
  function openModal(title, bodyNode, footerNodes) {
    closeModal();
    const o = document.createElement('div'); o.id = 'modal'; o.className = 'modal';
    o.innerHTML = '<div class="box"><div class="mh"><h3></h3><button class="x" aria-label="Закрыть">×</button></div><div class="mb"></div><div class="mf"></div></div>';
    $('h3', o).textContent = title;
    $('.mb', o).appendChild(bodyNode);
    (footerNodes || []).forEach(n => $('.mf', o).appendChild(n));
    o.addEventListener('mousedown', e => { if (e.target === o) closeModal(); });
    $('.x', o).onclick = closeModal;
    document.body.appendChild(o);
    const first = $('input,select', o); if (first) first.focus();
    return o;
  }
  function btn(text, cls, fn) { const b = document.createElement('button'); b.type = 'button'; b.className = 'btn ' + cls; b.textContent = text; b.onclick = fn; return b; }

  function showModal(res) {
    const body = document.createElement(res.mono ? 'pre' : 'div');
    body.className = res.mono ? 'mono-box' : 'lines';
    if (res.mono) body.textContent = res.lines.join('\n');
    else res.lines.forEach(l => { const d = document.createElement('div'); d.textContent = l; body.appendChild(d); });
    openModal(res.title, body, [btn('Закрыть', 'outline', closeModal)]);
  }

  function showForm(res) {
    const form = document.createElement('form');
    (res.fields || []).forEach(f => {
      const w = document.createElement('label'); w.className = 'fld';
      if (f.type === 'note') { w.innerHTML = '<span class="note">' + esc(f.label) + '</span>'; form.appendChild(w); return; }
      w.innerHTML = '<span>' + esc(f.label) + '</span>';
      let el;
      if (f.type === 'select') {
        el = document.createElement('select');
        (f.options || []).forEach(o => { const op = document.createElement('option'); op.value = o; op.textContent = o; if (f.value === o) op.selected = true; el.appendChild(op); });
      } else { el = document.createElement('input'); el.type = f.type === 'number' ? 'number' : 'text'; if (f.value) el.value = f.value; if (f.type === 'number') el.min = '0'; }
      el.name = f.name; w.appendChild(el); form.appendChild(w);
    });
    const submit = async () => {
      const values = {};
      new FormData(form).forEach((v, k) => values[k] = String(v));
      if (!Object.keys(values).length) values._ = '1'; // подтверждение без полей
      closeModal();
      await run({ role: role(), action: res.action, target: res.target, values });
    };
    form.onsubmit = e => { e.preventDefault(); submit(); };
    openModal(res.title, form, [btn('Отмена', 'outline', closeModal), btn(res.submitText || 'ОК', 'primary', submit)]);
  }

  function download(name, content) {
    const blob = new Blob([content], { type: 'text/plain;charset=utf-8' });
    const a = document.createElement('a'); a.href = URL.createObjectURL(blob); a.download = name;
    document.body.appendChild(a); a.click(); setTimeout(() => { URL.revokeObjectURL(a.href); a.remove(); }, 500);
  }

  // ---------- действия ----------
  let busy = false;
  async function run(payload) {
    if (busy) return; busy = true;
    try {
      const csrf = (document.querySelector('meta[name=csrf]') || {}).content || '';
      const r = await fetch(location.pathname + '?handler=Action', { method: 'POST', headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': csrf }, body: JSON.stringify(payload) });
      if (r.status === 401) { location.href = '/Login'; return; }
      if (!r.ok) { toast('Ошибка сервера: ' + r.status, 'bad'); return; }
      const res = await r.json();
      if (res.kind === 'form') { showForm(res); return; }
      if (res.kind === 'modal') { showModal(res); return; }
      if (res.kind === 'download') download(res.fileName, res.content);
      if (res.message) toast(res.message, res.tone);
      if (res.reload) { setTimeout(() => location.reload(), 600); return; }
      await refresh();
    } catch (e) { toast('Нет связи с сервером', 'bad'); }
    finally { busy = false; }
  }

  document.addEventListener('click', e => {
    const b = e.target.closest('[data-action]');
    if (b) {
      e.preventDefault();
      const values = {};
      if (b.dataset.input) { const i = $(b.dataset.input); if (i) values.code = i.value; }
      run({ role: role(), action: b.dataset.action, target: b.dataset.target || null, values: Object.keys(values).length ? values : null });
      return;
    }
    const n = e.target.closest('[data-nav]');
    if (n) { e.preventDefault(); toast('Раздел «' + n.dataset.nav + '» не входит в текущий прототип', 'info'); return; }
    const inf = e.target.closest('[data-info]');
    if (inf) { e.preventDefault(); info(inf.dataset.info); }
  });
  document.addEventListener('keydown', e => { if (e.key === 'Escape') closeModal(); });

  function info(kind) {
    const lines = kind === 'settings'
      ? ['Сервер: ASP.NET Core 8 (Kestrel)', 'Режим данных: демо (в памяти)', 'OPC/SCADA шлюз: Online 99.98%', 'Время сервера: ' + new Date().toLocaleString('ru-RU'), 'Пользователь: ' + ($('.user') ? $('.user').firstChild.textContent : '')]
      : ['1. Смена А: 07:00–19:00.', '2. Отклонения T° свыше +5 °C — карантин партии.', '3. Аварийная остановка — только по решению начальника смены.', '4. Все действия фиксируются в журнале.'];
    const body = document.createElement('div'); body.className = 'lines';
    lines.forEach(l => { const d = document.createElement('div'); d.textContent = l; body.appendChild(d); });
    openModal(kind === 'settings' ? 'Настройки сервера' : 'Справка регламента', body, [btn('Закрыть', 'outline', closeModal)]);
  }

  // ---------- обновление ----------
  async function refresh() {
    const el = wp(); if (!el) return;
    const r = await fetch(location.pathname + '?handler=Content', { headers: { 'X-Requested-With': 'fetch' }, redirect: 'manual' });
    if (r.type === 'opaqueredirect' || r.status === 401) { location.href = '/Login'; return; }
    if (!r.ok) return;
    el.innerHTML = await r.text();
    afterRender();
  }
  setInterval(() => {
    if ($('#modal') || document.hidden || busy) return;
    const a = document.activeElement;
    if (a && (a.tagName === 'INPUT' || a.tagName === 'SELECT')) return;
    refresh();
  }, 5000);

  // ---------- поиск по таблицам ----------
  function applyFilter() {
    const s = $('#search'); const q = s ? s.value.trim().toLowerCase() : '';
    document.querySelectorAll('#wp tbody tr').forEach(tr => { tr.hidden = q && !tr.textContent.toLowerCase().includes(q); });
  }
  const s = $('#search'); if (s) s.addEventListener('input', applyFilter);

  // ---------- графики (SVG) ----------
  const NS = 'http://www.w3.org/2000/svg';
  function mk(tag, attrs, text) { const e = document.createElementNS(NS, tag); for (const k in attrs) e.setAttribute(k, attrs[k]); if (text != null) e.textContent = text; return e; }
  function niceStep(range, n) { const raw = range / n, p = Math.pow(10, Math.floor(Math.log10(raw))), f = raw / p; return (f <= 1 ? 1 : f <= 2 ? 2 : f <= 5 ? 5 : 10) * p; }

  function drawChart(el) {
    const d = JSON.parse(el.dataset.chart);
    const W = 760, H = 270, L = 52, R = 16, T = 34, Bm = 34, pw = W - L - R, ph = H - T - Bm;
    const all = d.plan.concat(d.fact);
    let lo = 0, hi = Math.max(...all);
    if (d.kind === 'line') { lo = Math.min(...all) - 1; hi = Math.max(...all) + 1; }
    const step = niceStep(hi - lo || 1, 4);
    lo = d.kind === 'line' ? Math.floor(lo / step) * step : 0; hi = Math.ceil(hi / step) * step;
    const y = v => T + ph - (v - lo) / (hi - lo) * ph;
    const n = d.labels.length, gw = pw / n;
    const svg = mk('svg', { viewBox: `0 0 ${W} ${H}`, class: 'chart-svg', role: 'img', 'aria-label': d.title });
    const fmt = v => (Math.abs(v) >= 1000 ? Math.round(v).toLocaleString('ru-RU') : (Number.isInteger(v) ? v : v.toFixed(1)));

    for (let v = lo; v <= hi + 1e-9; v += step) {
      svg.appendChild(mk('line', { x1: L, x2: W - R, y1: y(v), y2: y(v), class: 'grid' }));
      svg.appendChild(mk('text', { x: L - 8, y: y(v) + 4, 'text-anchor': 'end', class: 'ax' }, fmt(v)));
    }
    d.labels.forEach((lb, i) => svg.appendChild(mk('text', { x: L + gw * i + gw / 2, y: H - 12, 'text-anchor': 'middle', class: 'ax' }, lb)));

    if (d.kind === 'bars') {
      const bw = Math.min(34, gw * 0.3);
      d.labels.forEach((lb, i) => {
        const cx = L + gw * i + gw / 2;
        const rp = mk('rect', { x: cx - bw - 2, y: y(d.plan[i]), width: bw, height: Math.max(0, y(lo) - y(d.plan[i])), rx: 3, class: 'b-plan' });
        rp.appendChild(mk('title', {}, `${d.planName}: ${fmt(d.plan[i])} ${d.unit}`));
        const last = i === n - 1;
        const rf = mk('rect', { x: cx + 2, y: y(d.fact[i]), width: bw, height: Math.max(0, y(lo) - y(d.fact[i])), rx: 3, class: 'b-fact' + (last ? ' live' : '') });
        rf.appendChild(mk('title', {}, `${d.factName}: ${fmt(d.fact[i])} ${d.unit}`));
        svg.appendChild(rp); svg.appendChild(rf);
        svg.appendChild(mk('text', { x: cx + 2 + bw / 2, y: y(d.fact[i]) - 5, 'text-anchor': 'middle', class: 'val' }, fmt(d.fact[i])));
      });
    } else {
      const pts = a => a.map((v, i) => [L + gw * i + gw / 2, y(v)]);
      const pl = pts(d.plan), pf = pts(d.fact);
      svg.appendChild(mk('polyline', { points: pl.map(p => p.join(',')).join(' '), class: 'l-plan', fill: 'none' }));
      svg.appendChild(mk('polyline', { points: pf.map(p => p.join(',')).join(' '), class: 'l-fact', fill: 'none' }));
      pf.forEach((p, i) => {
        const bad = d.fact[i] > d.plan[i];
        const c = mk('circle', { cx: p[0], cy: p[1], r: i === n - 1 ? 5 : 3.5, class: 'dot' + (bad ? ' over' : '') });
        c.appendChild(mk('title', {}, `${d.labels[i]}: ${fmt(d.fact[i])} ${d.unit}`));
        svg.appendChild(c);
      });
      const lp = pf[n - 1];
      svg.appendChild(mk('text', { x: lp[0], y: lp[1] - 10, 'text-anchor': 'middle', class: 'val' }, fmt(d.fact[n - 1]) + ' ' + d.unit));
    }
    // легенда
    const lg = (x, cls, txt) => { svg.appendChild(mk('rect', { x, y: 10, width: 12, height: 12, rx: 2, class: cls })); svg.appendChild(mk('text', { x: x + 18, y: 20, class: 'ax' }, txt)); };
    lg(L, d.kind === 'bars' ? 'b-plan' : 'lg-plan', d.planName + ', ' + d.unit);
    lg(L + 190, d.kind === 'bars' ? 'b-fact' : 'lg-fact', d.factName + ', ' + d.unit);
    el.innerHTML = ''; el.appendChild(svg);
  }

  function afterRender() { document.querySelectorAll('.chart').forEach(el => { try { drawChart(el); } catch (e) { console.error(e); } }); applyFilter(); }
  afterRender();
})();
