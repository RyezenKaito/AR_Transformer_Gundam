const $ = id => document.getElementById(id);
const titles = {ppo: 'PPO + GRU', advisor: 'Skill Advisor', alphazero: 'AlphaZero'};
const colors = {ppo: '#79d9af', advisor: '#a8bcf5', alphazero: '#d9b482'};
const views = ['overview', 'metrics', 'logs', 'results'];
let current = null;
let activeView = 'overview';
let paused = false;
let busy = false;
let requestVersion = 0;
let renderedRun = '';

const fmt = (value, digits = 2) => Number.isFinite(value)
  ? value.toLocaleString('vi-VN', {maximumFractionDigits: digits}) : '—';
const pct = value => Number.isFinite(value) ? `${fmt(value)}%` : '—';
const date = seconds => Number.isFinite(seconds) ? new Date(seconds * 1000).toLocaleString('vi-VN') : '—';
function duration(seconds) {
  if (!Number.isFinite(seconds)) return '—';
  const minutes = Math.floor(Math.max(0, seconds) / 60);
  return `${Math.floor(minutes / 60)}h ${String(minutes % 60).padStart(2, '0')}m`;
}
function element(tag, className, text) {
  const node = document.createElement(tag);
  if (className) node.className = className;
  if (text !== undefined) node.textContent = text;
  return node;
}
function link(path, label) {
  const anchor = element('a', '', label);
  anchor.href = `/file?run=${encodeURIComponent(current.run)}&path=${encodeURIComponent(path)}`;
  anchor.target = '_blank';
  anchor.rel = 'noopener';
  return anchor;
}
function deltaLabel(value) {
  return Number.isFinite(value) ? `${value > 0 ? '+' : ''}${fmt(value)} đpt` : '—';
}
function deltaClass(value) {
  if (!Number.isFinite(value) || value === 0) return '';
  return value > 0 ? 'positive' : 'negative';
}
function evaluation(model) {
  const records = model.eval.filter(record => Number.isFinite(record.score));
  const baseline = records.find(record => record.baseline === true || record.update === 0);
  const latest = records.filter(record => !record.baseline && record.update !== 0).at(-1);
  const best = records.length ? Math.max(...records.map(record => record.score)) : null;
  const delta = baseline && latest ? latest.score - baseline.score : null;
  return {records, baseline, latest, best, delta};
}
function updateOptions(select, options, preferred) {
  const signature = JSON.stringify(options);
  if (select.dataset.options !== signature) {
    const selected = preferred || select.value;
    select.replaceChildren(...options.map(([value, label]) => {
      const option = element('option', '', label);
      option.value = value;
      return option;
    }));
    if (options.some(([value]) => value === selected)) select.value = selected;
    select.dataset.options = signature;
  } else if (preferred && options.some(([value]) => value === preferred)) {
    select.value = preferred;
  }
}
function drawChart(canvas, series, options = {}) {
  const width = canvas.clientWidth;
  if (!width) return;
  const height = canvas.clientHeight;
  const ratio = window.devicePixelRatio || 1;
  canvas.width = Math.round(width * ratio);
  canvas.height = Math.round(height * ratio);
  const ctx = canvas.getContext('2d');
  ctx.scale(ratio, ratio);
  ctx.font = '12px Segoe UI';
  ctx.fillStyle = '#9298a4';
  const points = series.flatMap(item => item.points).filter(p => Number.isFinite(p[0]) && Number.isFinite(p[1]));
  if (!points.length) {
    ctx.textAlign = 'center';
    ctx.fillText('Chưa có dữ liệu', width / 2, height / 2);
    canvas.onmousemove = null;
    return;
  }
  const left = 53, right = width - 14, top = 25, bottom = height - 27;
  const minX = 0;
  const maxX = Math.max(1, options.maxMinutes || 0, ...points.map(point => point[0]));
  const values = points.map(point => point[1]);
  if (Number.isFinite(options.baseline)) values.push(options.baseline);
  let minY = Math.min(...values), maxY = Math.max(...values);
  const padding = Math.max((maxY - minY) * .18, options.percent ? 5 : Math.abs(maxY) * .05 || .01);
  minY -= padding;
  maxY += padding;
  if (options.percent) { minY = Math.max(0, minY); maxY = Math.min(100, maxY); }
  if (maxY <= minY) maxY = minY + 1;
  const x = value => left + (value - minX) / (maxX - minX) * (right - left);
  const y = value => bottom - (value - minY) / (maxY - minY) * (bottom - top);
  const axisDigits = Math.max(Math.abs(minY), Math.abs(maxY)) < .01 ? 6 : 1;
  ctx.textAlign = 'right';
  for (let i = 0; i < 3; i++) {
    const value = minY + (maxY - minY) * i / 2;
    ctx.strokeStyle = '#2a2d33';
    ctx.lineWidth = 1;
    ctx.beginPath(); ctx.moveTo(left, y(value)); ctx.lineTo(right, y(value)); ctx.stroke();
    ctx.fillStyle = '#8d95a3'; ctx.fillText(fmt(value, axisDigits), left - 9, y(value) + 4);
  }
  ctx.textAlign = 'left';
  ctx.fillText('0', left, height - 5);
  ctx.textAlign = 'right';
  ctx.fillText(`${fmt(maxX, 1)} phút`, right, height - 5);
  if (Number.isFinite(options.baseline)) {
    ctx.setLineDash([4, 4]); ctx.strokeStyle = '#777f8d';
    ctx.beginPath(); ctx.moveTo(left, y(options.baseline)); ctx.lineTo(right, y(options.baseline)); ctx.stroke();
    ctx.setLineDash([]);
  }
  let legendX = left;
  series.forEach((item, index) => {
    const color = item.color || ['#79d9af', '#a8bcf5', '#dfbb89', '#c39ee8'][index % 4];
    const valid = item.points.filter(p => Number.isFinite(p[0]) && Number.isFinite(p[1]));
    if (!options.hideLegend) {
      ctx.textAlign = 'left'; ctx.fillStyle = color; ctx.fillText(item.label, legendX, 12);
      legendX += ctx.measureText(item.label).width + 18;
    }
    ctx.strokeStyle = color; ctx.fillStyle = color; ctx.lineWidth = 1.7;
    ctx.beginPath();
    valid.forEach((point, i) => {
      if (i === 0) ctx.moveTo(x(point[0]), y(point[1]));
      else ctx.lineTo(x(point[0]), y(point[1]));
    });
    ctx.stroke();
    const markers = options.markers ? valid : valid.slice(-1);
    for (const point of markers) {
      ctx.beginPath(); ctx.arc(x(point[0]), y(point[1]), 3, 0, Math.PI * 2); ctx.fill();
    }
  });
  canvas.onmousemove = event => {
    const time = (event.offsetX - left) / (right - left) * maxX;
    canvas.title = series.map(item => {
      const valid = item.points.filter(p => Number.isFinite(p[0]) && Number.isFinite(p[1]));
      if (!valid.length) return '';
      const nearest = valid.reduce((best, p) => Math.abs(p[0] - time) < Math.abs(best[0] - time) ? p : best);
      return `${item.label} · ${fmt(nearest[0], 1)} phút · ${fmt(nearest[1], 6)}${options.percent ? '%' : ''}`;
    }).filter(Boolean).join('\n');
  };
}
function metricSeries(records, keys, multiplier = 1) {
  return keys.map(([key, label]) => ({label, points: records
    .filter(record => Number.isFinite(record.elapsed_s) && Number.isFinite(record[key]))
    .map(record => [record.elapsed_s / 60, record[key] * multiplier])}));
}
function renderOverviewHeader() {
  const {meta, now, pipeline} = current;
  const start = Date.parse(meta.started.replace(' ', 'T') + '+07:00') / 1000;
  const deadline = Number(meta.train_deadline);
  const progress = deadline > start ? Math.min(100, Math.max(0, (now - start) / (deadline - start) * 100)) : 0;
  const states = {training: 'Đang train', finalizing: 'Đang đánh giá & export', completed: 'Đã hoàn tất', failed: 'Pipeline có lỗi'};
  $('phase').textContent = states[pipeline.state] || (current.report_ready ? 'Đã có báo cáo' : now > deadline ? 'Đã qua deadline train' : 'Ngân sách thời gian train');
  $('percentage').textContent = `${fmt(progress, 1)}%`;
  $('bar').style.width = `${progress}%`;
  $('bar').parentElement.setAttribute('aria-valuenow', progress.toFixed(1));
  const ended = ['finalizing', 'completed', 'failed'].includes(pipeline.state);
  $('timeline').textContent = `Bắt đầu ${meta.started.slice(11, 16)} · đã qua ${duration(now - start)}`;
  $('remaining').textContent = ended ? 'Đã kết thúc train' : duration(deadline - now);
  $('deadline').textContent = `Deadline ${meta.train_deadline_local.slice(11, 16)} · UTC+7`;
  const actual = Object.values(current.models).map(model => model.train.at(-1)?.device).filter(Boolean);
  const device = actual[0] || meta.device || '—';
  $('device').textContent = device.startsWith('cuda') ? 'GPU · CUDA' : device === 'cpu' ? 'CPU' : device;
  const gpuMatch = current.console.match(/training device: cuda \(([^)]+)\)/);
  $('device-note').textContent = gpuMatch ? gpuMatch[1].replace('NVIDIA GeForce ', '').replace(' Laptop GPU', '') : device;
  $('model-count').textContent = `${Object.keys(current.models).length} model`;
  $('init').textContent = meta.init === 'current' ? 'Tiếp tục từ checkpoint gốc' : 'Khởi tạo mới';
  $('run-subtitle').textContent = `${meta.started.slice(0, 10).split('-').reverse().join('/')} · ${duration(meta.hours * 3600)} ngân sách · ${meta.init === 'current' ? 'Train tiếp' : 'Train mới'}`;
  $('path').textContent = current.path;
}
function makeModelCard(name) {
  const panel = element('article', `card model-card ${name}`);
  panel.dataset.model = name;
  // All interpolated model identifiers come from the server's fixed model allowlist.
  panel.innerHTML = `
    <div class="card-heading"><div class="model-title"><span class="model-line" aria-hidden="true"></span><h3></h3></div><span class="status"></span></div>
    <div class="model-description"></div>
    <div class="eval-summary">
      <div><span class="label">Eval mới nhất</span><div class="eval-main"></div></div>
      <div class="eval-side"><span class="label">Baseline</span><strong class="baseline-value"></strong></div>
      <div class="eval-side"><span class="label">Tốt nhất</span><strong class="best-value"></strong></div>
    </div>
    <div class="eval-change"></div>
    <div class="eval-chart"><div class="plot-legend"><span>Eval</span><span class="baseline-legend">Baseline</span></div><canvas role="img" aria-label="Eval ${titles[name] || name}"></canvas></div>
    <div class="breakdown-heading"><h4></h4><span class="caption breakdown-note"></span></div>
    <table><thead><tr><th scope="col">Nhóm</th><th scope="col">Baseline</th><th scope="col">Mới nhất</th><th scope="col">Thay đổi</th></tr></thead><tbody></tbody></table>
    <div class="model-bottom"></div>`;
  panel.querySelector('h3').textContent = titles[name] || name;
  panel.querySelector('.model-description').textContent = name === 'ppo' ? 'Bot chiến đấu · PPO + GRU' : name === 'advisor' ? 'Gợi ý mục tiêu & kỹ năng · PPO + GRU' : 'Bot chiến đấu · MCTS';
  panel.querySelector('h4').textContent = name === 'advisor' ? 'Theo Gundam' : 'Theo level';
  return panel;
}
function modelStatus(model) {
  const reason = model.status?.stop_reason;
  const reasons = {eval_decline: 'Đã dừng · eval giảm', eval_plateau: 'Đã dừng · eval đi ngang', deadline: 'Đã hết thời gian'};
  if (model.status?.state === 'finished') return {label: reasons[reason] || reason || 'Đã dừng', className: 'status'};
  const age = model.train_file ? current.now - model.train_file.modified : null;
  if (age === null) return {label: 'Chờ dữ liệu train', className: 'status'};
  if (age < 120) return {label: 'Log đang cập nhật', className: 'status fresh'};
  return {label: `Log cũ ${duration(age)}`, className: 'status warning'};
}
function renderModels() {
  const names = Object.keys(current.models);
  if (renderedRun !== current.run || $('models').children.length !== names.length) {
    $('models').replaceChildren(...names.map(makeModelCard));
    renderedRun = current.run;
  }
  for (const panel of $('models').children) {
    const name = panel.dataset.model;
    const model = current.models[name];
    const last = model.train.at(-1) || {};
    const {records, baseline, latest, best, delta} = evaluation(model);
    const status = modelStatus(model);
    panel.querySelector('.status').textContent = status.label;
    panel.querySelector('.status').className = status.className;
    panel.querySelector('.eval-main').textContent = latest ? pct(latest.score) : '—';
    panel.querySelector('.baseline-value').textContent = pct(baseline?.score);
    panel.querySelector('.best-value').textContent = pct(best);
    const change = panel.querySelector('.eval-change');
    change.className = `eval-change ${deltaClass(delta)}`;
    change.textContent = latest
      ? Number.isFinite(delta) ? `${deltaLabel(delta)} so với baseline · eval tại phút ${fmt(latest.elapsed_s / 60, 1)}` : `Eval tại phút ${fmt(latest.elapsed_s / 60, 1)} · lượt này chưa ghi baseline`
      : baseline ? 'Chờ lần eval đầu tiên sau cập nhật trọng số' : 'Đang chờ đánh giá model';
    panel.querySelector('.baseline-legend').hidden = !baseline;
    const evalSeries = metricSeries(records, [['score', 'Eval']]);
    evalSeries[0].color = colors[name];
    drawChart(panel.querySelector('canvas'), evalSeries, {
      percent: true, baseline: baseline?.score, markers: true, hideLegend: true,
      maxMinutes: last.elapsed_s / 60,
    });
    const initialGroups = baseline?.by_level || baseline?.by_gundam || {};
    const latestGroups = latest?.by_level || latest?.by_gundam || {};
    const groups = [...new Set([...Object.keys(initialGroups), ...Object.keys(latestGroups)])];
    const body = panel.querySelector('tbody');
    body.replaceChildren();
    for (const group of groups) {
      const before = initialGroups[group];
      const after = latestGroups[group];
      const diff = Number.isFinite(before) && Number.isFinite(after) ? after - before : null;
      const row = element('tr');
      row.append(element('td', '', name === 'advisor' ? group.replace('StrikeRouge', 'Strike Rouge') : `Level ${group}`),
        element('td', 'muted', pct(before)), element('td', '', pct(after)), element('td', deltaClass(diff), deltaLabel(diff)));
      body.append(row);
    }
    if (!groups.length) {
      const row = element('tr');
      const cell = element('td', 'muted', 'Dữ liệu chi tiết sẽ xuất hiện sau eval.'); cell.colSpan = 4; row.append(cell); body.append(row);
    }
    panel.querySelector('.breakdown-note').textContent = name === 'ppo' ? 'Điểm tổng lấy level ≥15' : 'Tỷ lệ người chơi thắng';
    const bottom = panel.querySelector('.model-bottom'); bottom.replaceChildren();
    for (const [label, value] of [
      ['Update', fmt(last.update ?? last.iter, 0)],
      [name === 'ppo' ? 'Steps' : 'Trận train', fmt(last.steps ?? last.episodes ?? last.games, 0)],
      ['Train win', pct(name === 'advisor' ? last.train_win_rate * 100 : last.win_rate_pct)],
    ]) {
      const span = element('span'); span.append(document.createTextNode(`${label} `), element('b', '', value)); bottom.append(span);
    }
  }
}
function stat(label, value) {
  const node = element('div', 'stat');
  node.append(element('span', 'label', label), element('strong', '', value));
  return node;
}
function detailRow(label, value) {
  const row = element('div', 'detail-row');
  row.append(element('span', '', label), element('span', '', value));
  return row;
}
function renderMetrics() {
  const name = $('metric-model').value;
  const model = current.models[name];
  if (!model) return;
  const last = model.train.at(-1) || {};
  const config = current.config?.[name] || {};
  let learningRate = last.lr;
  let lrLabel = 'Learning rate';
  if (!Number.isFinite(learningRate) && Number.isFinite(config.lr) && Number.isFinite(last.progress)) {
    learningRate = config.lr * Math.max(name === 'advisor' ? .2 : .15, 1 - last.progress);
    lrLabel = 'LR theo lịch';
  }
  $('training-stats').replaceChildren(
    stat('Update', fmt(last.update ?? last.iter, 0)),
    stat(lrLabel, fmt(learningRate, 7)),
    stat('Approx. KL', fmt(last.approx_kl, 6)),
    stat(name === 'advisor' ? 'XAI accuracy' : 'Entropy', name === 'advisor' ? pct(last.xai_acc * 100) : fmt(last.entropy, 4)),
  );
  const losses = name === 'advisor'
    ? [['policy', 'Policy'], ['value', 'Value'], ['q', 'Q'], ['xai', 'XAI']]
    : name === 'alphazero' ? [['policy_loss', 'Policy'], ['value_loss', 'Value']] : [['pg_loss', 'Policy'], ['vf_loss', 'Value']];
  drawChart($('loss-chart'), metricSeries(model.train, losses));
  drawChart($('reward-chart'), metricSeries(model.train, [[name === 'advisor' ? 'avg_reward' : 'avg_return', 'Reward']]));
  drawChart($('train-chart'), metricSeries(model.train,
    [[name === 'advisor' ? 'train_win_rate' : name === 'alphazero' ? 'selfplay_win_pct' : 'win_rate_pct', 'Train win rate']], name === 'advisor' ? 100 : 1), {percent: true});
  const excluded = ['elapsed_s', 'update', 'steps', 'episodes', 'games', 'iter', 'progress'];
  const numeric = [...new Set(model.train.flatMap(record => Object.keys(record)
    .filter(key => Number.isFinite(record[key]) && !excluded.includes(key))))];
  const preferred = sessionStorage.getItem(`metric-${name}`);
  updateOptions($('metric-key'), numeric.map(key => [key, key]), preferred);
  $('metric-key').disabled = numeric.length === 0;
  const key = $('metric-key').value;
  drawChart($('extra-chart'), metricSeries(model.train, [[key, key || 'Metric']]));
  const details = $('training-details'); details.replaceChildren();
  for (const checkpoint of model.checkpoints) {
    details.append(detailRow(checkpoint.name, `${fmt(checkpoint.bytes / 1048576)} MB · ${date(checkpoint.modified)}`));
  }
  if (!model.checkpoints.length) details.append(detailRow('Checkpoint', 'Chưa có checkpoint'));
  const monitor = model.status?.early_stopping || model.eval.at(-1)?.early_stopping;
  const stopping = config.early_stopping;
  if (monitor) {
    details.append(detailRow('Early stopping', `${monitor.evaluations} eval · ${monitor.bad_evals} lần không cải thiện · ${monitor.drop_evals} lần giảm liên tiếp`));
  }
  if (stopping) {
    details.append(detailRow('Ngưỡng dừng', stopping.enabled === false ? 'Đã tắt' : `Giảm ≥${stopping.max_drop_pct ?? 5} đpt × ${stopping.drop_patience ?? 3} eval, hoặc đi ngang ${stopping.patience ?? 4} eval`));
    details.append(detailRow('Thời gian học tối thiểu', `${stopping.min_train_min ?? 60} phút · ít nhất ${stopping.min_evals ?? 4} eval`));
  }
  details.append(detailRow('Cập nhật dữ liệu train', date(model.train_file?.modified)));
  details.append(detailRow('Lịch đánh giá', Number.isFinite(config.eval_every_min) ? `Mỗi ${config.eval_every_min} phút, sau khi hoàn tất update` : 'Xem cấu hình lượt train'));
  details.append(detailRow('Thiết bị', last.device || current.meta.device || '—'));
  const downloads = $('metric-downloads'); downloads.replaceChildren();
  if (model.train_file) downloads.append(link(`${name}/train_log.jsonl`, 'Train JSONL'));
  if (model.eval_file) downloads.append(link(`${name}/eval_log.jsonl`, 'Eval JSONL'));
}
function renderLogs() {
  const source = $('log-source').value;
  const raw = source === 'console' ? current.console : current.models[source]?.log;
  const search = $('filter').value.toLowerCase();
  const lines = (raw || '').split('\n').filter(line => line.toLowerCase().includes(search)).join('\n');
  const text = lines || (search ? 'Không có dòng khớp bộ lọc.' : 'Chưa có log cho nguồn này.');
  const box = $('logs');
  if (box.textContent !== text) {
    const position = box.scrollTop;
    box.textContent = text;
    box.scrollTop = $('follow').checked ? box.scrollHeight : position;
  }
}
function emptyState(title, description) {
  const node = element('div', 'card empty-state');
  node.append(element('h3', '', title), element('p', '', description));
  return node;
}
function renderResults() {
  const links = $('report-links');
  links.replaceChildren(link('config_effective.json', 'Cấu hình'));
  if (current.report_ready) links.append(link('REPORT.md', 'Báo cáo'));
  if (Object.keys(current.summary).length) links.append(link('summary.json', 'Summary JSON'));
  const results = $('results'); results.replaceChildren();
  const grid = element('div', 'result-grid');
  for (const [name, value] of Object.entries(current.summary)) {
    if (name.endsWith('_error')) {
      grid.append(emptyState(`${titles[name.replace('_error', '')] || name} · Lỗi đánh giá`, String(value)));
      continue;
    }
    if (!value || typeof value !== 'object') continue;
    const card = element('article', 'card result-card');
    const heading = element('div', 'result-heading');
    const gate = value.gate || {};
    heading.append(element('h3', '', titles[name] || name), element('span', `gate ${gate.pass ? 'positive' : 'negative'}`, gate.pass ? 'ĐẠT' : 'CHƯA ĐẠT'));
    card.append(heading, detailRow('Điểm candidate', pct(gate.candidate_score)), detailRow('Điểm production', pct(gate.production_score)));
    if (typeof gate.difficulty_curve_ok === 'boolean') card.append(detailRow('Đường cong độ khó', gate.difficulty_curve_ok ? 'Đạt' : 'Chưa đạt'));
    if (Number.isFinite(gate.xai_consistency)) card.append(detailRow('XAI consistency', pct(gate.xai_consistency * 100)));
    grid.append(card);
  }
  if (grid.children.length) results.append(grid);
  else results.append(emptyState('Chưa có kết quả cuối lượt train', 'Báo cáo, kiểm tra ONNX và so sánh với model production sẽ xuất hiện khi pipeline hoàn tất bước finalize.'));
  const gallery = $('figures');
  const signature = JSON.stringify([current.run, current.figures]);
  if (gallery.dataset.files !== signature) {
    gallery.replaceChildren();
    for (const file of current.figures) {
      const anchor = link(`figures/${file}`, '');
      const image = element('img'); image.src = anchor.href; image.alt = file; image.loading = 'lazy';
      anchor.append(image); gallery.append(anchor);
    }
    gallery.dataset.files = signature;
  }
}
function renderActiveView() {
  if (!current) return;
  if (activeView === 'overview') renderModels();
  if (activeView === 'metrics') renderMetrics();
  if (activeView === 'logs') renderLogs();
  if (activeView === 'results') renderResults();
}
function selectView(view) {
  activeView = view;
  for (const name of views) {
    $(`view-${name}`).hidden = name !== view;
    $(`tab-${name}`).classList.toggle('active', name === view);
    if (name === view) $(`tab-${name}`).setAttribute('aria-current', 'page');
    else $(`tab-${name}`).removeAttribute('aria-current');
  }
  renderActiveView();
}
function render() {
  renderOverviewHeader();
  const modelOptions = Object.keys(current.models).map(name => [name, titles[name] || name]);
  updateOptions($('metric-model'), modelOptions);
  updateOptions($('log-source'), [['console', 'Pipeline'], ...modelOptions]);
  renderActiveView();
}
async function fetchJSON(url) {
  const response = await fetch(url, {cache: 'no-store', signal: AbortSignal.timeout(10000)});
  if (!response.ok) throw new Error(`HTTP ${response.status}`);
  return response.json();
}
function updateConnection() {
  $('pause').textContent = paused ? 'Tiếp tục cập nhật' : 'Tạm dừng cập nhật';
  $('pause').setAttribute('aria-pressed', String(paused));
  $('connection').textContent = paused ? 'Đã tạm dừng cập nhật' : `Cập nhật ${new Date().toLocaleTimeString('vi-VN')}`;
  $('connection').classList.toggle('online', !paused);
}
async function refresh(force = false) {
  if (busy || (paused && !force)) return;
  busy = true;
  const version = requestVersion;
  try {
    const listing = await fetchJSON('/api/runs');
    if (version !== requestVersion) return;
    updateOptions($('run'), listing.runs.map(name => [name, name]));
    if (!listing.runs.length) throw new Error('Chưa có lượt train trong thư mục runs');
    const name = $('run').value;
    const data = await fetchJSON(`/api/snapshot?run=${encodeURIComponent(name)}`);
    if (version !== requestVersion) return;
    current = data;
    render();
    $('error').hidden = true;
    updateConnection();
  } catch (error) {
    if (version !== requestVersion) return;
    $('error').textContent = `Chưa đọc được dữ liệu · ${error.message}. ${paused ? 'Bấm tiếp tục để kết nối lại.' : 'Tự thử lại sau 5 giây.'}`;
    $('error').hidden = false;
    $('connection').textContent = 'Mất kết nối';
    $('connection').classList.remove('online');
  } finally {
    busy = false;
    if (version !== requestVersion) refresh(true);
  }
}
for (const view of views) $(`tab-${view}`).onclick = () => selectView(view);
$('run').onchange = () => { requestVersion++; refresh(true); };
$('pause').onclick = () => {
  paused = !paused;
  updateConnection();
  if (!paused) refresh();
};
$('metric-model').onchange = renderMetrics;
$('metric-key').onchange = () => {
  sessionStorage.setItem(`metric-${$('metric-model').value}`, $('metric-key').value);
  renderMetrics();
};
$('log-source').onchange = () => { if (current) renderLogs(); };
$('filter').oninput = () => { if (current) renderLogs(); };
$('follow').onchange = () => { if ($('follow').checked) $('logs').scrollTop = $('logs').scrollHeight; };
$('download').onclick = () => {
  if (!current) return;
  const source = $('log-source').value;
  const text = source === 'console' ? current.console : current.models[source]?.log || '';
  const url = URL.createObjectURL(new Blob([text], {type: 'text/plain;charset=utf-8'}));
  const anchor = element('a');
  anchor.href = url;
  anchor.download = `${current.run}-${source}-tail.log`;
  anchor.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
};
let resizeTimer;
window.addEventListener('resize', () => {
  clearTimeout(resizeTimer);
  resizeTimer = setTimeout(renderActiveView, 150);
});
refresh();
setInterval(refresh, 5000);
