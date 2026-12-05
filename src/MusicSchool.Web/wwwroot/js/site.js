// Клієнтська логіка застосунку. Жодних inline-скриптів: усе тут, щоб працювала сувора CSP.
(function () {
  'use strict';

  // ---- CSRF-токен для всіх запитів htmx ----
  var csrf = document.querySelector('meta[name="csrf-token"]');
  document.body.addEventListener('htmx:configRequest', function (e) {
    if (csrf) e.detail.headers['RequestVerificationToken'] = csrf.content;
    // Порожні фільтри не потрапляють в адресу: /Students?q=Бо замість ?q=Бо&ageFrom=&ageTo=…
    if (e.detail.verb === 'get') {
      var p = e.detail.parameters;
      if (p instanceof FormData) {
        Array.from(p.keys()).forEach(function (k) { if (p.get(k) === '') p.delete(k); });
      } else if (p) {
        Object.keys(p).forEach(function (k) { if (p[k] === '') delete p[k]; });
      }
    }
  });

  // ---- Темна / світла тема ----
  var toggle = document.getElementById('theme-toggle');
  function syncIcon() {
    if (!toggle) return;
    var dark = document.documentElement.getAttribute('data-bs-theme') === 'dark';
    toggle.innerHTML = dark ? '<i class="bi bi-sun"></i>' : '<i class="bi bi-moon-stars"></i>';
  }
  if (toggle) {
    syncIcon();
    toggle.addEventListener('click', function () {
      var next = document.documentElement.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
      document.documentElement.setAttribute('data-bs-theme', next);
      try { localStorage.setItem('theme', next); } catch (e) { }
      syncIcon();
      document.dispatchEvent(new CustomEvent('themechange'));
    });
  }

  // ---- Toast-повідомлення ----
  function showToasts(root) {
    (root || document).querySelectorAll('.toast[data-autoshow]').forEach(function (el) {
      el.removeAttribute('data-autoshow');
      bootstrap.Toast.getOrCreateInstance(el, { delay: 4500 }).show();
    });
  }
  window.appToast = function (text, kind) {
    var box = document.getElementById('toasts');
    if (!box) return;
    var el = document.createElement('div');
    el.className = 'toast align-items-center border-0 text-bg-' + (kind || 'success');
    el.setAttribute('role', 'status');
    el.innerHTML = '<div class="d-flex"><div class="toast-body"></div><button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Закрити"></button></div>';
    el.querySelector('.toast-body').textContent = text;
    box.appendChild(el);
    bootstrap.Toast.getOrCreateInstance(el, { delay: 4500 }).show();
  };

  // ---- Модальне підтвердження видалення ----
  var modalEl = document.getElementById('deleteModal');
  if (modalEl) {
    modalEl.addEventListener('hidden.bs.modal', function () {
      document.getElementById('deleteModalBody').innerHTML =
        '<div class="modal-body text-center py-5"><div class="spinner-border" role="status"><span class="visually-hidden">Завантаження…</span></div></div>';
    });
  }
  document.body.addEventListener('click', function (e) {
    var btn = e.target.closest('[data-delete-url]');
    if (!btn) return;
    e.preventDefault();
    bootstrap.Modal.getOrCreateInstance(modalEl).show();
    htmx.ajax('GET', btn.getAttribute('data-delete-url'), { target: '#deleteModalBody', swap: 'innerHTML' });
  });

  // ---- Рядки таблиць-посилання (клік по рядку відкриває картку) ----
  document.body.addEventListener('click', function (e) {
    var row = e.target.closest('tr[data-href]');
    if (!row || e.target.closest('a,button,input,select,label,form')) return;
    window.location.href = row.getAttribute('data-href');
  });

  // ---- Ширина смуг прогресу задається через data-атрибут (без inline-style через CSP) ----
  function applyBars(root) {
    (root || document).querySelectorAll('[data-width]').forEach(function (el) {
      el.style.width = Math.min(100, Math.max(0, parseFloat(el.getAttribute('data-width')) || 0)) + '%';
    });
  }

  // ---- Підтвердження для форм із data-confirm ----
  document.body.addEventListener('submit', function (e) {
    var f = e.target;
    if (f.hasAttribute('data-confirm') && !window.confirm(f.getAttribute('data-confirm'))) e.preventDefault();
  });

  document.body.addEventListener('click', function (e) {
    var b = e.target.closest('[data-confirm-click]');
    if (b && !window.confirm(b.getAttribute('data-confirm-click'))) e.preventDefault();
  });

  // ---- Експорт CSV з поточними фільтрами (адреса оновлюється htmx через hx-push-url) ----
  document.body.addEventListener('click', function (e) {
    var a = e.target.closest('a[data-csv-link]');
    if (!a) return;
    var params = new URLSearchParams(location.search);
    params.set('handler', 'Csv');
    a.href = location.pathname + '?' + params.toString();
  });

  // ---- Автовідправка фільтрів при зміні select/checkbox ----
  document.body.addEventListener('change', function (e) {
    var f = e.target.form;
    if (f && f.hasAttribute('data-autosubmit') && e.target.matches('select, input[type=checkbox], input[type=date], input[type=number]')) {
      htmx.trigger(f, 'submit');
    }
  });

  // ---- Закриття підказок пошуку ----
  document.addEventListener('click', function (e) {
    var box = document.getElementById('search-suggest');
    if (box && !e.target.closest('.global-search')) box.innerHTML = '';
  });

  // ---- Маска телефону: завжди +380 і лише цифри (максимум 9 після коду) ----
  document.body.addEventListener('input', function (e) {
    var el = e.target;
    if (!el.matches || !el.matches('input[data-phone]')) return;
    var digits = el.value.replace(/\D/g, '');
    if (digits.indexOf('380') === 0) digits = digits.slice(3);
    else if (digits.indexOf('0') === 0) digits = digits.slice(1);
    el.value = '+380' + digits.slice(0, 9);
  });

  // ---- Підставляємо суму оплати з вартості програми при виборі запису ----
  document.body.addEventListener('change', function (e) {
    var sel = e.target;
    if (!sel.matches || !sel.matches('select[data-fee-target]')) return;
    var opt = sel.options[sel.selectedIndex];
    var input = document.querySelector(sel.getAttribute('data-fee-target'));
    if (opt && input && opt.getAttribute('data-fee')) input.value = opt.getAttribute('data-fee');
  });

  // ---- Мобільні фільтри: згортаємо всі поля, крім першого ----
  function setupFilters(root) {
    (root || document).querySelectorAll('form.filters').forEach(function (f) {
      var fields = Array.prototype.filter.call(f.children, function (c) { return c.tagName === 'DIV'; });
      if (fields.length < 3 || f.querySelector('.filter-toggle-wrap')) return;
      var active = fields.slice(1).filter(function (d) {
        return Array.prototype.some.call(d.querySelectorAll('input:not([type=hidden]),select'), function (i) { return i.value !== ''; });
      }).length;
      var wrap = document.createElement('div');
      wrap.className = 'col-12 filter-toggle-wrap';
      wrap.innerHTML = '<button type="button" class="btn btn-sm btn-outline-secondary w-100"><i class="bi bi-sliders me-1"></i>Фільтри</button>';
      var btn = wrap.firstChild;
      if (active > 0) btn.insertAdjacentHTML('beforeend', ' <span class="badge text-bg-primary ms-1">' + active + '</span>');
      btn.setAttribute('aria-expanded', 'false');
      btn.addEventListener('click', function () {
        var open = f.classList.toggle('open');
        btn.setAttribute('aria-expanded', open ? 'true' : 'false');
      });
      fields[0].insertAdjacentElement('afterend', wrap);
    });
  }

  function init(root) {
    setupFilters(root); showToasts(root); applyBars(root); }
  document.addEventListener('DOMContentLoaded', function () { init(document); });
  document.body.addEventListener('htmx:afterSwap', function (e) { init(e.detail.target); });
  document.body.addEventListener('htmx:responseError', function () {
    window.appToast('Помилка сервера. Спробуйте ще раз.', 'danger');
  });

  // ---- Тижневий розклад на телефоні: перемикач днів (делегування — працює й після htmx-заміни) ----
  function selectDay(btn) {
    var tabs = btn.closest('.day-tabs');
    var grid = tabs.parentElement.querySelector('.week-grid');
    tabs.querySelectorAll('[data-day-tab]').forEach(function (b) {
      var on = b === btn;
      b.setAttribute('aria-selected', on ? 'true' : 'false');
      b.tabIndex = on ? 0 : -1;
    });
    grid.querySelectorAll('.day-col').forEach(function (c) {
      c.classList.toggle('is-active', c.id === 'day-' + btn.getAttribute('data-day-tab'));
    });
  }
  document.addEventListener('click', function (e) {
    var btn = e.target.closest('[data-day-tab]');
    if (btn) selectDay(btn);
  });
  document.addEventListener('keydown', function (e) {
    var btn = e.target.closest && e.target.closest('[data-day-tab]');
    if (!btn || (e.key !== 'ArrowRight' && e.key !== 'ArrowLeft')) return;
    var all = Array.prototype.slice.call(btn.parentElement.querySelectorAll('[data-day-tab]'));
    var next = all[(all.indexOf(btn) + (e.key === 'ArrowRight' ? 1 : all.length - 1)) % all.length];
    next.focus(); selectDay(next); e.preventDefault();
  });

  // ---- Повідомлення від сервера через заголовок HX-Trigger: {"toast": {...}} ----
  document.body.addEventListener('toast', function (e) {
    if (e.detail) window.appToast(e.detail.text, e.detail.kind);
  });

  // ---- PWA: реєстрація service worker ----
  if ('serviceWorker' in navigator && location.protocol !== 'file:') {
    window.addEventListener('load', function () { navigator.serviceWorker.register('/sw.js').catch(function () { }); });
  }
})();
