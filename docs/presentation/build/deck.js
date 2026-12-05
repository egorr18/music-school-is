// Презентація до захисту курсової «Музична школа» (pptxgenjs).
// Запуск: NODE_PATH=<node_modules> node deck.js <вихідний.pptx> <шлях до apply_theme.js>
const path = require('path');
const { execSync } = require('child_process');
const pptxgen = require('pptxgenjs');
const React = require('react');
const ReactDOMServer = require('react-dom/server');
const sharp = require('sharp');
const fa = require('react-icons/fa6');

const [OUT, APPLY_THEME] = process.argv.slice(2);
const ROOT = path.resolve(__dirname, '../../..');
const SHOT = f => path.join(ROOT, 'docs/screenshots', f);
const BUILD = f => path.join(ROOT, 'docs/report/build', f);

const THEME = {
  name: 'Music School',
  headFontFace: 'Cambria',
  bodyFontFace: 'Calibri',
  colors: {
    dk1: '1E1B3A', lt1: 'FFFFFF', dk2: '1B1640', lt2: 'F1F0FA',
    accent1: '4F46E5', accent2: 'F59E0B', accent3: '10B981', accent4: 'E11D48', accent5: '7C3AED', accent6: '64748B',
    hlink: '4F46E5', folHlink: '7C3AED',
  },
};
const HEX = THEME.colors;

const pres = new pptxgen();
pres.layout = 'LAYOUT_WIDE';   // 13.33 × 7.5
pres.author = 'Король Єгор Ігорович';
pres.title = 'Музична школа — захист курсової роботи';
pres.theme = { headFontFace: THEME.headFontFace, bodyFontFace: THEME.bodyFontFace };
const C = pres.SchemeColor;
const W = 13.333, H = 7.5, M = 0.6;

// ---------- Макети ----------
pres.defineSlideMaster({
  title: 'DARK',
  background: { color: C.text2 },
  objects: [
    { placeholder: { options: { name: 'title', type: 'title', x: M, y: 2.2, w: W - 2 * M, h: 1.6, fontFace: THEME.headFontFace, fontSize: 40, bold: true, color: C.background1, valign: 'bottom', align: 'left', margin: 0 }, text: '' } },
    { placeholder: { options: { name: 'body', type: 'body', x: M, y: 4.0, w: W - 2 * M, h: 1.2, fontSize: 20, color: 'C7D2FE', valign: 'top', margin: 0 }, text: '' } },
  ],
});
pres.defineSlideMaster({
  title: 'CONTENT',
  background: { color: C.background1 },
  margin: [0.5, 0.6, 0.6, 0.6],
  slideNumber: { x: W - 1.1, y: H - 0.45, w: 0.6, h: 0.3, fontSize: 10, color: C.accent6, align: 'right' },
  objects: [
    { placeholder: { options: { name: 'title', type: 'title', x: M, y: 0.35, w: W - 2 * M, h: 0.8, fontFace: THEME.headFontFace, fontSize: 32, bold: true, color: C.text2, valign: 'middle', margin: 0 }, text: '' } },
    { text: { text: 'Король Є. І., ТЦР-31 · База даних «Музична школа»', options: { x: M, y: H - 0.45, w: 7, h: 0.3, fontSize: 10, color: C.accent6, margin: 0 } } },
  ],
});

// ---------- Допоміжне ----------
async function icon(Comp, hex = 'FFFFFF') {
  const svg = ReactDOMServer.renderToStaticMarkup(React.createElement(Comp, { color: '#' + hex, size: 256 }));
  const buf = await sharp(Buffer.from(svg)).png().toBuffer();
  return 'image/png;base64,' + buf.toString('base64');
}
function imgSize(file) {
  const o = execSync(`sips -g pixelWidth -g pixelHeight "${file}"`).toString();
  return { w: +o.match(/pixelWidth: (\d+)/)[1], h: +o.match(/pixelHeight: (\d+)/)[1] };
}
/** Зображення, вписане в рамку (x, y, w, h) з центруванням і легкою тінню. */
function fit(slide, file, x, y, w, h, { shadow = true, name } = {}) {
  const s = imgSize(file);
  let iw = w, ih = w * s.h / s.w;
  if (ih > h) { ih = h; iw = h * s.w / s.h; }
  slide.addImage({ path: file, x: x + (w - iw) / 2, y: y + (h - ih) / 2, w: iw, h: ih, objectName: name,
    shadow: shadow ? { type: 'outer', color: '000000', opacity: 0.18, blur: 8, offset: 2, angle: 90 } : undefined });
  return { x: x + (w - iw) / 2, y: y + (h - ih) / 2, w: iw, h: ih };
}
/** Іконка в кольоровому колі — наскрізний мотив. */
function badge(slide, data, x, y, d = 0.62, fill = C.accent1) {
  slide.addShape(pres.shapes.OVAL, { x, y, w: d, h: d, fill: { color: fill }, line: { type: 'none' } });
  const p = d * 0.27;
  slide.addImage({ data, x: x + p, y: y + p, w: d - 2 * p, h: d - 2 * p });
}
function card(slide, x, y, w, h, name) {
  slide.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y, w, h, rectRadius: 0.12, fill: { color: C.background2 }, line: { type: 'none' }, objectName: name });
}
const text = (slide, t, o) => slide.addText(t, { isTextBox: true, margin: 0, fontSize: 15, color: C.text1, valign: 'top', ...o });
const caption = (slide, t, x, y, w) => text(slide, t, { x, y, w, h: 0.3, fontSize: 11, color: C.accent6, align: 'center' });
const content = (title, section) => { const s = pres.addSlide({ masterName: 'CONTENT', sectionTitle: section }); s.addText(title, { placeholder: 'title' }); return s; };

(async () => {
  const I = {};
  for (const [k, comp, color] of [
    ['music', fa.FaMusic], ['cal', fa.FaCalendarCheck], ['money', fa.FaMoneyBillWave], ['chart', fa.FaChartColumn],
    ['lock', fa.FaLock], ['student', fa.FaUserGraduate], ['link', fa.FaLink], ['clock', fa.FaClock],
    ['wallet', fa.FaWallet], ['trophy', fa.FaTrophy], ['star', fa.FaStar], ['code', fa.FaCode],
    ['db', fa.FaDatabase], ['shield', fa.FaShieldHalved], ['layers', fa.FaLayerGroup], ['vial', fa.FaVial],
    ['mobile', fa.FaMobileScreen], ['bolt', fa.FaBolt], ['check', fa.FaCheck], ['arrow', fa.FaArrowRight],
    ['docker', fa.FaDocker], ['github', fa.FaGithub], ['paint', fa.FaPalette], ['key', fa.FaKey],
  ]) I[k] = await icon(comp, color);

  // 1. Титул
  pres.addSection({ title: 'Вступ' });
  {
    const s = pres.addSlide({ masterName: 'DARK', sectionTitle: 'Вступ' });
    badge(s, I.music, M, 1.1, 0.9, C.accent1);
    s.addText('Розробка та проєктування бази даних «Музична школа»', { placeholder: 'title' });
    s.addText('Курсова робота з дисципліни «Технології проектування та адміністрування баз даних та сховищ даних» · варіант 12', { placeholder: 'body' });
    text(s, [
      { text: 'Виконав: ', options: { color: '94A3B8' } }, { text: 'студент групи ТЦР-31 Король Єгор Ігорович', options: { color: 'FFFFFF', breakLine: true } },
      { text: 'Керівник: ', options: { color: '94A3B8' } }, { text: 'ст. викладач кафедри ТЦР Гордієнко К. О.', options: { color: 'FFFFFF' } },
    ], { x: M, y: 5.6, w: 9, h: 0.8, fontSize: 16 });
    text(s, 'ДУІКТ · Київ — 2026', { x: W - M - 4, y: 6.6, w: 4, h: 0.4, fontSize: 14, color: '94A3B8', align: 'right' });
    s.addNotes('Добрий день. Тема курсової — розробка стратегії, аналіз, концептуальне моделювання та проєктування бази даних «Музична школа». Результат — база даних на MS SQL Server і вебзастосунок на ASP.NET Core з EF Core.');
  }

  // 2. Предметна область і мета
  {
    const s = content('Предметна область і мета', 'Вступ');
    card(s, M, 1.45, 5.3, 5.2, 'domain-card');
    text(s, 'Музична школа сьогодні', { x: M + 0.35, y: 1.7, w: 4.6, h: 0.45, fontSize: 20, bold: true, color: C.text2, fontFace: THEME.headFontFace });
    text(s, [
      { text: 'Відділи, викладачі, інструменти й навчальні програми', options: { bullet: true, breakLine: true } },
      { text: 'Учень вчиться за кількома програмами в різних викладачів', options: { bullet: true, breakLine: true } },
      { text: 'Тижневий розклад, щомісячні оплати', options: { bullet: true, breakLine: true } },
      { text: 'Концерти, іспити й конкурси з оцінками', options: { bullet: true, breakLine: true } },
      { text: 'Досі — паперові журнали й окремі таблиці', options: { bullet: true } },
    ], { x: M + 0.35, y: 2.3, w: 4.6, h: 3.0, fontSize: 16, paraSpaceAfter: 8 });
    text(s, [{ text: '11', options: { fontSize: 40, bold: true, color: C.accent1 } }, { text: '  таблиць предметної області', options: { fontSize: 15, color: C.text1 } }],
      { x: M + 0.35, y: 5.45, w: 4.6, h: 0.8, valign: 'middle' });
    const goals = [
      [I.cal, 'Розклад без накладок', 'Система сама не дає поставити два заняття в одну аудиторію, викладачеві чи учневі'],
      [I.money, 'Борги видно одразу', 'Хто не оплатив поточний місяць і на яку суму'],
      [I.chart, 'Звіти без ручного підрахунку', 'Навантаження, учні за інструментами, фінанси, успішність'],
      [I.lock, 'Доступ за ролями', 'Викладач бачить лише своїх учнів, без фінансів і телефонів батьків'],
    ];
    goals.forEach(([ic, h, d], i) => {
      const y = 1.5 + i * 1.3;
      badge(s, ic, 6.5, y + 0.05);
      text(s, h, { x: 7.35, y, w: 5.4, h: 0.4, fontSize: 18, bold: true, color: C.text2 });
      text(s, d, { x: 7.35, y: y + 0.42, w: 5.4, h: 0.7, fontSize: 15, color: C.accent6 });
    });
    s.addNotes('Предметна область: школа з відділами, викладачами, програмами, учнями, розкладом, оплатами й подіями. Мета — єдина база й вебзастосунок: розклад без накладок, видимі борги, автоматичні звіти та розмежування доступу.');
  }

  // 3. Бізнес-правила
  pres.addSection({ title: 'Аналіз і модель' });
  {
    const s = content('Бізнес-правила предметної області', 'Аналіз і модель');
    const rules = [
      'Заняття в одній аудиторії не перетинаються в часі',
      'Викладач і учень не бувають на двох заняттях одночасно',
      'Інструмент «потрібне фортепіано» — лише аудиторія з фортепіано',
      'Учень записаний на програму лише один раз',
      'Оплата — лише за чинним записом, одна за місяць',
      'Вік учня на дату вступу — від 5 до 18 років',
      'Оцінка 1–12 — лише за іспит або конкурс',
      'Видалення викладача не видаляє записи учнів',
      'Боржник — немає оплати за поточний місяць',
      'Учня з оплатами чи оцінками видалити не можна',
    ];
    rules.forEach((r, i) => {
      const col = i < 5 ? 0 : 1, row = i % 5;
      const x = M + col * 6.15, y = 1.45 + row * 1.02;
      card(s, x, y, 5.9, 0.85, `rule-${i + 1}`);
      s.addShape(pres.shapes.OVAL, { x: x + 0.2, y: y + 0.15, w: 0.55, h: 0.55, fill: { color: i < 3 ? C.accent2 : C.accent1 }, line: { type: 'none' } });
      text(s, String(i + 1), { x: x + 0.2, y: y + 0.15, w: 0.55, h: 0.55, fontSize: 16, bold: true, color: C.background1, align: 'center', valign: 'middle' });
      text(s, r, { x: x + 0.95, y: y + 0.08, w: 4.8, h: 0.7, fontSize: 15, valign: 'middle' });
    });
    text(s, 'Правила 1–3 перевіряє сервіс розкладу в транзакції; решту — обмеження CHECK, UNIQUE, FK у базі й валідація форм', { x: M, y: 6.6, w: 11.5, h: 0.35, fontSize: 12, color: C.accent6 });
    s.addNotes('Десять основних бізнес-правил. Більшість із них — обмеження в самій базі: UNIQUE, CHECK, зовнішні ключі. Правила перетину в розкладі однією CHECK не виразити, тому їх перевіряє сервіс розкладу всередині транзакції з блокуванням.');
  }

  // 4. ER-діаграма
  {
    const s = content('Даталогічна модель (ER-діаграма)', 'Аналіз і модель');
    fit(s, BUILD('er.png'), M, 1.3, 7.6, 5.75, { shadow: false, name: 'er-diagram' });
    const x = 8.6;
    text(s, 'Ключові зв\'язки', { x, y: 1.45, w: 4.2, h: 0.4, fontSize: 20, bold: true, color: C.text2, fontFace: THEME.headFontFace });
    text(s, [
      { text: 'Учень ↔ програма (M:N) через Enrollments', options: { bullet: true, breakLine: true } },
      { text: 'Учень ↔ подія (M:N) через EventParticipants', options: { bullet: true, breakLine: true } },
      { text: 'Участь посилається на запис того самого учня: складений FK (EnrollmentId, StudentId)', options: { bullet: true, breakLine: true } },
      { text: 'Оплати й оцінки захищені від видалення (NO ACTION)', options: { bullet: true } },
    ], { x, y: 2.0, w: 4.2, h: 3.3, fontSize: 15, paraSpaceAfter: 8 });
    card(s, x, 5.45, 4.2, 1.15, 'nf-card');
    text(s, [{ text: '3НФ', options: { bold: true, color: C.accent1, fontSize: 22, breakLine: true } }, { text: 'Похідні значення (вік, борг) обчислюються, а не зберігаються', options: { fontSize: 13 } }],
      { x: x + 0.25, y: 5.55, w: 3.75, h: 1.0 });
    s.addNotes('ER-діаграму побудовано з реальної схеми бази, тому вона збігається з таблицями. Зв\'язки «багато до багатьох» реалізовано асоціативними таблицями. Особливий момент — складений зовнішній ключ участі в події: участь можна прив\'язати лише до запису того самого учня.');
  }

  // 5–6. Ключові сутності
  const entities = (title, items, notes, footnote) => {
    const s = content(title, 'Аналіз і модель');
    const w = 3.85, gap = 0.3;
    items.forEach(([ic, name, table, attrs, rules], i) => {
      const x = M + i * (w + gap), y = 1.45;
      card(s, x, y, w, 4.45, `entity-${table}`);
      badge(s, ic, x + 0.3, y + 0.3);
      text(s, name, { x: x + 1.1, y: y + 0.28, w: w - 1.3, h: 0.4, fontSize: 19, bold: true, color: C.text2 });
      text(s, table, { x: x + 1.1, y: y + 0.66, w: w - 1.3, h: 0.3, fontSize: 12, color: C.accent6, fontFace: 'Courier New' });
      text(s, 'Атрибути', { x: x + 0.3, y: y + 1.2, w: w - 0.6, h: 0.3, fontSize: 13, bold: true, color: C.accent1 });
      text(s, attrs, { x: x + 0.3, y: y + 1.5, w: w - 0.6, h: 0.9, fontSize: 15 });
      text(s, 'Обмеження', { x: x + 0.3, y: y + 2.45, w: w - 0.6, h: 0.3, fontSize: 13, bold: true, color: C.accent1 });
      text(s, rules.map((r, k) => ({ text: r, options: { bullet: true, breakLine: k < rules.length - 1 } })), { x: x + 0.3, y: y + 2.75, w: w - 0.6, h: 1.6, fontSize: 15, paraSpaceAfter: 4 });
    });
    badge(s, I.db, M, 6.12, 0.5);
    text(s, footnote, { x: M + 0.7, y: 6.12, w: W - 2 * M - 0.7, h: 0.5, fontSize: 15, color: C.text1, valign: 'middle' });
    s.addNotes(notes);
  };
  entities('Ключові сутності: навчання', [
    [I.student, 'Учень', 'Students', 'ПІБ, дата народження, телефон батьків, дата вступу, rowversion',
      ['CK_Students_Age: 5–18 років на дату вступу', 'CK_Students_Phone: +380XXXXXXXXX', 'Не видаляється з історією']],
    [I.link, 'Запис на програму', 'Enrollments', 'Учень, програма, викладач, дата початку, статус',
      ['UQ (StudentId, CourseId)', 'Статус: навчається / призупинено / завершив', 'Викладач → SET NULL']],
    [I.clock, 'Заняття', 'Lessons', 'Запис, аудиторія, день тижня, час початку, тривалість',
      ['Тривалість 30/45/60/90 хв', 'У межах 08:00–20:00', 'UQ (аудиторія, день, час)']],
  ], 'Три центральні сутності навчального процесу. Запис на програму — асоціативна сутність між учнем і програмою з власним статусом і викладачем. Заняття прив\'язане до запису, а не напряму до учня.', 'Довідники Departments, Teachers, Instruments, Courses, Classrooms — з UNIQUE на назвах і CHECK на форматах і діапазонах');
  entities('Ключові сутності: оплати й події', [
    [I.wallet, 'Оплата', 'Payments', 'Запис, сума, дата оплати, оплачений місяць, спосіб',
      ['UQ (EnrollmentId, PeriodMonth)', 'Сума > 0 і не менша за тариф', 'Місяць — перше число']],
    [I.trophy, 'Подія', 'Events', 'Назва, тип, дата й час, аудиторія',
      ['Тип: концерт / іспит / конкурс', 'Аудиторія → SET NULL', 'Індекс за датою']],
    [I.star, 'Участь у події', 'EventParticipants', 'Подія, учень, запис, твір, оцінка',
      ['Оцінка 1–12 або NULL', 'UQ (EventId, StudentId)', 'FK (EnrollmentId, StudentId)']],
  ], 'Оплата — одна за місяць на запис. Подія може бути концертом, іспитом або конкурсом. Участь у події прив\'язана до конкретного запису учня, тому оцінку бачить і змінює лише викладач цієї програми, а у звіті успішності вона рахується один раз.', 'Усі обмеження мають імена PK_, FK_, UQ_, CK_ — за ними застосунок перекладає помилки бази в зрозумілі повідомлення');

  // 7. Архітектура
  pres.addSection({ title: 'Інформаційна система' });
  {
    const s = content('Архітектура інформаційної системи', 'Інформаційна система');
    fit(s, BUILD('arch.png'), M, 1.35, 7.4, 5.4, { shadow: false, name: 'architecture' });
    const x = 8.45;
    const items = [
      [I.layers, 'Шари', 'Сторінка Razor → сервіс бізнес-логіки → EF Core → SQL Server'],
      [I.code, 'Code First', 'Класи й Fluent API → міграції → db/schema.sql'],
      [I.db, 'Правила двічі', 'Обмеження діють і в базі даних, і у формах'],
    ];
    items.forEach(([ic, h, d], i) => {
      const y = 1.5 + i * 1.65;
      badge(s, ic, x, y);
      text(s, h, { x: x + 0.85, y, w: 3.4, h: 0.4, fontSize: 18, bold: true, color: C.text2 });
      text(s, d, { x: x + 0.85, y: y + 0.42, w: 3.4, h: 1.0, fontSize: 15, color: C.accent6 });
    });
    s.addNotes('Запит браузера проходить через проміжне ПЗ ASP.NET Core: HTTPS, заголовки безпеки, автентифікацію. Далі обробник сторінки викликає сервіси — розкладу, оплат, звітів — і лише вони звертаються до бази через EF Core.');
  }

  // 8. Стек
  {
    const s = content('Технології та чому саме вони', 'Інформаційна система');
    const stack = [
      [I.code, 'ASP.NET Core 8 Razor Pages', 'Сторінка й обробник поруч; вбудовані валідація, CSRF, автентифікація'],
      [I.db, 'EF Core 8 + MS SQL Server', 'LINQ → параметризований SQL; продовження практичних робіт курсу'],
      [I.key, 'ASP.NET Core Identity', 'Хеш паролів, ролі, блокування після 5 невдалих входів'],
      [I.paint, 'Bootstrap 5 · htmx · Chart.js', 'Фільтри без перезавантаження, адаптивний дизайн, графіки'],
      [I.vial, 'xUnit · SQL Server у тестах', '26 модульних і 17 інтеграційних тестів'],
      [I.docker, 'Docker · GitHub Actions', 'Запуск однією командою; CI на кожну зміну'],
    ];
    stack.forEach(([ic, h, d], i) => {
      const col = i % 3, row = Math.floor(i / 3);
      const w = 3.85, x = M + col * (w + 0.3), y = 1.5 + row * 2.6;
      card(s, x, y, w, 2.3, `stack-${i}`);
      badge(s, ic, x + 0.3, y + 0.3);
      text(s, h, { x: x + 0.3, y: y + 1.05, w: w - 0.6, h: 0.45, fontSize: 17, bold: true, color: C.text2 });
      text(s, d, { x: x + 0.3, y: y + 1.5, w: w - 0.6, h: 0.75, fontSize: 14, color: C.accent6 });
    });
    s.addNotes('Стек обрано як продовження практичних робіт: C#, ADO.NET, Dapper, EF Core. Razor Pages дає захист від CSRF і валідацію з коробки. htmx оновлює списки без перезавантаження сторінки без важкого JS-фреймворку.');
  }

  // 9. Безпека й цілісність
  {
    const s = content('Безпека та цілісність даних', 'Інформаційна система');
    const col = (x, ic, title, items, name) => {
      card(s, x, 1.45, 5.9, 4.35, name);
      badge(s, ic, x + 0.35, 1.75);
      text(s, title, { x: x + 1.2, y: 1.85, w: 4.4, h: 0.45, fontSize: 20, bold: true, color: C.text2, fontFace: THEME.headFontFace });
      text(s, items.map((t, k) => ({ text: t, options: { bullet: true, breakLine: k < items.length - 1 } })), { x: x + 0.35, y: 2.6, w: 5.2, h: 3.1, fontSize: 16, paraSpaceAfter: 9 });
    };
    col(M, I.shield, 'Безпека', [
      'Ролі «Адміністратор» і «Викладач»; викладач бачить лише учнів зі своїми чинними записами',
      'Без фінансів і телефонів батьків для викладача; чужий учень — 403',
      'Параметризовані запити EF Core, CSP без inline-скриптів, токен CSRF',
      'Обмеження спроб входу й блокування облікового запису',
    ], 'security');
    col(M + 6.15, I.db, 'Цілісність', [
      'Розклад: перевірка й запис в одній транзакції під sp_getapplock',
      'Одночасне редагування ловить rowversion',
      'Оплати й оцінки не видаляються разом з учнем (FK NO ACTION)',
      'Зміна й запис у журнал — одна транзакція; телефони маскуються',
    ], 'integrity');
    badge(s, I.vial, M, 6.12, 0.5, C.accent3);
    text(s, 'Перевірено тестом: два паралельні збереження занять із перетином — у базу потрапляє лише одне', { x: M + 0.7, y: 6.12, w: W - 2 * M - 0.7, h: 0.5, fontSize: 15, valign: 'middle' });
    s.addNotes('Два адміністратори могли б одночасно побачити вільну аудиторію і зберегти накладку. Тому перевірка й запис заняття виконуються в одній транзакції під ексклюзивним блокуванням sp_getapplock. Інтеграційний тест це перевіряє на справжньому SQL Server.');
  }

  // 10. Запити
  {
    const s = content('8 інформаційно-пошукових запитів', 'Інформаційна система');
    const q = ['Розклад викладача чи аудиторії', 'Боржники за місяць із сумою', 'Учні за інструментами', 'Навантаження викладачів',
      'Фінансовий звіт за період', 'Успішність (HAVING, AVG)', 'Розширений пошук учнів', 'Завантаженість аудиторій'];
    q.forEach((t, i) => {
      const y = 1.45 + i * 0.66;
      s.addShape(pres.shapes.OVAL, { x: M, y: y + 0.05, w: 0.46, h: 0.46, fill: { color: i === 4 ? C.accent2 : C.accent1 }, line: { type: 'none' } });
      text(s, String(i + 1), { x: M, y: y + 0.05, w: 0.46, h: 0.46, fontSize: 14, bold: true, color: C.background1, align: 'center', valign: 'middle' });
      text(s, t, { x: M + 0.65, y: y + 0.03, w: 4.4, h: 0.5, fontSize: 16, valign: 'middle', bold: i === 4 });
    });
    text(s, 'LINQ → SQL: JOIN, GROUP BY, агрегати, CSV', { x: M, y: 6.7, w: 5.2, h: 0.3, fontSize: 12, color: C.accent6 });
    const shot = SHOT('report-finance.jpg');
    const fw = 6.9, fh = 5.4;
    const sz = imgSize(shot);
    const cropped = await sharp(shot).extract({ left: 0, top: 0, width: sz.w, height: Math.round(sz.w * fh / fw) }).jpeg({ quality: 88 }).toBuffer();
    s.addImage({ data: 'image/jpeg;base64,' + cropped.toString('base64'), x: 5.85, y: 1.4, w: fw, h: fh, objectName: 'finance-report',
      shadow: { type: 'outer', color: '000000', opacity: 0.18, blur: 8, offset: 2, angle: 90 } });
    caption(s, 'Запит 5 у системі: фільтри, показники й таблиця результату', 5.85, 6.85, fw);
    s.addNotes('Вісім запитів написано мовою LINQ; EF Core перетворює їх на SQL. Наприклад, фінансовий звіт: фільтр за датами й способом оплати, групування за програмою, сума й середнє. На сторінці звіту видно SQL, який EF Core надіслав до бази.');
  }

  // 11. Інтерфейс
  pres.addSection({ title: 'Результати' });
  {
    const s = content('Інтерфейс: дашборд і розклад', 'Результати');
    const w = 5.95, h = w * 900 / 1440;
    fit(s, SHOT('dashboard.jpg'), M, 1.55, w, h, { name: 'dashboard' });
    fit(s, SHOT('conflict.jpg'), M + w + 0.23, 1.55, w, h, { name: 'conflict' });
    caption(s, 'Дашборд адміністратора: показники, графіки, заняття на сьогодні', M, 1.65 + h, w);
    caption(s, 'Форма заняття: конфлікт розкладу виявлено ще до збереження', M + w + 0.23, 1.65 + h, w);
    text(s, [
      { text: 'CRUD для всіх 11 сутностей · ', options: { bold: true, color: C.text2 } },
      { text: 'перевірка форм на клієнті й сервері, помилки обмежень бази перекладаються в зрозумілі повідомлення', options: {} },
    ], { x: M, y: 5.9, w: W - 2 * M, h: 0.6, fontSize: 15 });
    s.addNotes('Головна адміністратора — показники, графіки надходжень, заняття, що залишилися на сьогодні. Праворуч — форма заняття: після зміни поля сервер одразу показує перетини з іншими заняттями.');
  }

  // 12. Викладач і телефон
  {
    const s = content('Кабінет викладача й мобільний вигляд', 'Результати');
    const w = 6.6, h = w * 900 / 1440;
    fit(s, SHOT('teacher-dashboard.jpg'), M, 1.5, w, h, { name: 'teacher-dashboard' });
    caption(s, 'Найближче заняття першим, лише власні показники', M, 1.6 + h, w);
    text(s, [
      { text: 'Викладач бачить тільки учнів зі своїми чинними записами', options: { bullet: true, breakLine: true } },
      { text: 'Оцінку змінює лише викладач програми, за якою учень виступав', options: { bullet: true } },
    ], { x: M, y: 5.95, w: w, h: 0.9, fontSize: 14, paraSpaceAfter: 4 });
    const mw = 1.72, mh = mw * 1688 / 780;
    ['mobile-dashboard.jpg', 'mobile-students.jpg', 'mobile-schedule.jpg'].forEach((f, i) =>
      fit(s, SHOT(f), 7.6 + i * (mw + 0.17), 1.5, mw, mh, { name: f.replace('.jpg', '') }));
    caption(s, 'Телефон: картки замість таблиць, перемикач днів', 7.6, 1.6 + mh, 3 * mw + 0.34);
    s.addNotes('Головна викладача першою показує найближче заняття з посиланням на учня; якщо сьогодні уроків немає — наступний навчальний день. На телефоні таблиці стають картками, а розклад відкривається на сьогоднішньому дні.');
  }

  // 13. Якість
  {
    const s = content('Якість: швидкодія, доступність, тести', 'Результати');
    const stats = [['100', 'Lighthouse: продуктивність', C.accent3], ['100', 'Lighthouse: доступність', C.accent3], ['43', 'автотести (26 + 17 на SQL Server)', C.accent1], ['0', 'попереджень у збірці Release', C.accent1]];
    stats.forEach(([n, l, col], i) => {
      const x = M + i * 3.07;
      card(s, x, 1.5, 2.85, 2.3, `stat-${i}`);
      text(s, n, { x, y: 1.65, w: 2.85, h: 1.2, fontSize: 60, bold: true, color: col, align: 'center', valign: 'middle', fontFace: THEME.headFontFace });
      text(s, l, { x: x + 0.2, y: 2.9, w: 2.45, h: 0.75, fontSize: 14, align: 'center', color: C.text1 });
    });
    badge(s, I.github, M, 4.35);
    text(s, 'GitHub Actions на кожну зміну', { x: M + 0.85, y: 4.35, w: 5.2, h: 0.4, fontSize: 18, bold: true, color: C.text2 });
    text(s, 'Збірка, усі тести на справжньому SQL Server і запуск schema.sql → seed.sql → queries.sql на чистій базі', { x: M + 0.85, y: 4.78, w: 5.3, h: 1.0, fontSize: 15, color: C.accent6 });
    badge(s, I.check, M, 5.85, 0.62, C.accent3);
    text(s, 'Головний тест рецензії', { x: M + 0.85, y: 5.85, w: 5.2, h: 0.4, fontSize: 18, bold: true, color: C.text2 });
    text(s, 'Одна учениця, дві програми, два викладачі: картка, CSV, право на оцінку, звіт', { x: M + 0.85, y: 6.28, w: 5.3, h: 0.6, fontSize: 15, color: C.accent6 });
    fit(s, SHOT('lighthouse.jpg'), 7.0, 4.15, 5.73, 2.75, { name: 'lighthouse' });
    s.addNotes('Аудит Lighthouse у мобільному режимі — по сто балів. 43 автотести, з них 17 інтеграційних на справжньому SQL Server. GitHub Actions на кожну зміну збирає проєкт, проганяє тести й виконує SQL-скрипти на чистій базі.');
  }

  // 14. Висновки
  {
    const s = content('Висновки', 'Результати');
    card(s, M, 1.45, 5.9, 4.35, 'done');
    badge(s, I.check, M + 0.35, 1.75, 0.62, C.accent3);
    text(s, 'Зроблено', { x: M + 1.2, y: 1.85, w: 4.4, h: 0.45, fontSize: 20, bold: true, color: C.text2, fontFace: THEME.headFontFace });
    text(s, [
      '11 таблиць у 3НФ з іменованими PK, FK, UNIQUE, CHECK, DEFAULT',
      'SQL-скрипти створення, наповнення й запитів без помилок',
      'Вебзастосунок: повний CRUD, 8 запитів, пошук за кількома критеріями',
      'Ролі, журнал змін, захист від накладок у розкладі',
    ].map((t, k, a) => ({ text: t, options: { bullet: true, breakLine: k < a.length - 1 } })), { x: M + 0.35, y: 2.6, w: 5.2, h: 3.1, fontSize: 16, paraSpaceAfter: 9 });
    card(s, M + 6.15, 1.45, 5.9, 4.35, 'next');
    badge(s, I.arrow, M + 6.5, 1.75, 0.62, C.accent2);
    text(s, 'Перспективи й рекомендації', { x: M + 7.35, y: 1.85, w: 4.5, h: 0.45, fontSize: 20, bold: true, color: C.text2, fontFace: THEME.headFontFace });
    text(s, [
      'Оплата частинами й історія тарифів',
      'Історія призначень викладачів',
      'Перехід на актуальні версії .NET і SQL Server',
      'Для реальних даних: HTTPS, окремий користувач БД з мінімальними правами, резервні копії',
    ].map((t, k, a) => ({ text: t, options: { bullet: true, breakLine: k < a.length - 1 } })), { x: M + 6.5, y: 2.6, w: 5.2, h: 3.1, fontSize: 16, paraSpaceAfter: 9 });
    badge(s, I.github, M, 6.12, 0.5);
    text(s, 'Код, SQL-скрипти й інструкція запуску: github.com/egorr18/music-school-is', { x: M + 0.7, y: 6.12, w: W - 2 * M - 0.7, h: 0.5, fontSize: 15, valign: 'middle' });
    s.addNotes('Підсумок: база даних у третій нормальній формі з повним набором обмежень і вебзастосунок з усіма вимогами курсової. Перед роботою з реальними даними потрібні HTTPS, окремий користувач бази з мінімальними правами й резервне копіювання.');
  }

  // 15. Дякую
  {
    const s = pres.addSlide({ masterName: 'DARK', sectionTitle: 'Результати' });
    badge(s, I.music, M, 1.1, 0.9, C.accent1);
    s.addText('Дякую за увагу!', { placeholder: 'title' });
    s.addText('Готовий відповісти на запитання', { placeholder: 'body' });
    badge(s, I.github, M, 5.6, 0.6, C.accent1);
    text(s, 'github.com/egorr18/music-school-is', { x: M + 0.8, y: 5.6, w: 8, h: 0.6, fontSize: 18, color: C.background1, valign: 'middle',
      hyperlink: { url: 'https://github.com/egorr18/music-school-is' } });
    s.addNotes('Дякую за увагу. Код, SQL-скрипти й інструкція запуску — у репозиторії GitHub.');
  }

  await pres.writeFile({ fileName: OUT });
  const { applyTheme } = require(APPLY_THEME);
  await applyTheme(OUT, THEME);
  console.log('OK', OUT);
})().catch(e => { console.error(e); process.exit(1); });
