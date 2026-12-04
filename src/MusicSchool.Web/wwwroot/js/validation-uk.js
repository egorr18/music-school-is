// Українські повідомлення клієнтської валідації (jQuery Validation). Серверна валідація дублює ці перевірки.
(function ($) {
  if (!$ || !$.validator) return;
  $.extend($.validator.messages, {
    required: 'Поле обов’язкове.',
    email: 'Введіть коректний e-mail.',
    url: 'Введіть коректну адресу.',
    date: 'Введіть коректну дату.',
    number: 'Введіть число.',
    digits: 'Лише цифри.',
    maxlength: $.validator.format('Не більше {0} символів.'),
    minlength: $.validator.format('Не менше {0} символів.'),
    rangelength: $.validator.format('Від {0} до {1} символів.'),
    range: $.validator.format('Значення від {0} до {1}.'),
    max: $.validator.format('Значення не більше {0}.'),
    min: $.validator.format('Значення не менше {0}.'),
    step: $.validator.format('Значення має бути кратним {0}.')
  });
})(window.jQuery);
