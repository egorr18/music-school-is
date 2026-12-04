// Застосовує збережену тему ще до відмалювання сторінки, щоб не було «спалаху» світлої теми.
(function () {
  try {
    var saved = localStorage.getItem('theme');
    var theme = saved || (window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
    document.documentElement.setAttribute('data-bs-theme', theme);
  } catch (e) { /* localStorage недоступний — лишаємо світлу тему */ }
})();
