// Графіки дашборду (Chart.js). Дані беруться з data-атрибутів canvas, тож inline-скрипти не потрібні.
(function () {
  'use strict';
  var charts = [];
  function read(el) {
    return {
      labels: (el.getAttribute('data-labels') || '').split('|').filter(Boolean),
      values: (el.getAttribute('data-values') || '').split('|').filter(Boolean).map(Number)
    };
  }
  function colors() {
    var dark = document.documentElement.getAttribute('data-bs-theme') === 'dark';
    return { text: dark ? '#cbd5e1' : '#475569', grid: dark ? 'rgba(148,163,184,.15)' : 'rgba(100,116,139,.15)' };
  }
  function draw() {
    charts.forEach(function (c) { c.destroy(); });
    charts = [];
    var c = colors();
    Chart.defaults.color = c.text;
    Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;

    var inc = document.getElementById('incomeChart');
    if (inc) {
      var d = read(inc);
      var ctx = inc.getContext('2d');
      var grad = ctx.createLinearGradient(0, 0, 0, 260);
      grad.addColorStop(0, 'rgba(79,70,229,.35)');
      grad.addColorStop(1, 'rgba(79,70,229,0)');
      charts.push(new Chart(inc, {
        type: 'line',
        data: { labels: d.labels, datasets: [{ data: d.values, borderColor: '#6366f1', backgroundColor: grad, fill: true, tension: .35, pointRadius: 4, pointBackgroundColor: '#6366f1' }] },
        options: {
          maintainAspectRatio: false, plugins: { legend: { display: false },
            tooltip: { callbacks: { label: function (x) { return x.parsed.y.toLocaleString('uk-UA') + ' ₴'; } } } },
          scales: { y: { grid: { color: c.grid }, ticks: { callback: function (v) { return (v / 1000) + ' тис.'; } } }, x: { grid: { display: false } } }
        }
      }));
    }
    var cat = document.getElementById('categoryChart');
    if (cat) {
      var e = read(cat);
      charts.push(new Chart(cat, {
        type: 'doughnut',
        data: { labels: e.labels, datasets: [{ data: e.values, backgroundColor: ['#6366f1', '#10b981', '#f59e0b', '#f43f5e', '#8b5cf6'], borderWidth: 0 }] },
        options: { maintainAspectRatio: false, cutout: '62%', plugins: { legend: { position: 'bottom', labels: { boxWidth: 12, padding: 14 } } } }
      }));
    }
  }
  draw();
  document.addEventListener('themechange', draw);
})();
