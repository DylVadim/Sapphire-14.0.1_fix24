import { PubSub } from '../../_common/PubSub/PubSub.js';

// Vadim_Dyl_39309162: ограничения вложений (до 10 МБ, как на макете)
const MAX_FILE_SIZE = 10 * 1024 * 1024;
const ALLOWED_EXTENSIONS = [
    'pdf',
    'doc',
    'docx',
    'xls',
    'xlsx',
    'jpg',
    'jpeg',
    'png',
    'gif',
    'webp',
    'bmp',
    'heic',
    'mp4',
    'mov',
    'avi',
    'webm',
    'mkv',
    'm4v',
    '3gp',
];

function plural(count, forms) {
    const rest100 = Math.abs(count) % 100;
    const rest10 = rest100 % 10;
    if (rest100 > 10 && rest100 < 20) {
        return forms[2];
    }
    if (rest10 > 1 && rest10 < 5) {
        return forms[1];
    }
    if (rest10 === 1) {
        return forms[0];
    }
    return forms[2];
}

function getDigits(value) {
    return String(value || '').replace(/\D/gu, '');
}

function hasExtension(file) {
    const name = String((file && file.name) || '');
    const dot = name.lastIndexOf('.');
    if (dot < 0) {
        return false;
    }
    return ALLOWED_EXTENSIONS.indexOf(name.substring(dot + 1).toLowerCase()) !== -1;
}

function formatFileSize(bytes) {
    const size = Number(bytes) || 0;
    if (size < 1024) {
        return `${size} Б`;
    }
    if (size < 1024 * 1024) {
        return `${Math.max(1, Math.round(size / 1024))} КБ`;
    }
    return `${(size / (1024 * 1024)).toFixed(1).replace('.', ',')} МБ`;
}

function pad2(value) {
    return value < 10 ? `0${value}` : `${value}`;
}

/* @ngInject */
function FeedbackCtrl($http, toaster, /*GlorySoft_014*/ Upload, $q, $window, $timeout, $translate, $injector) {
    const ctrl = this;
    //const timerProcessCompany;//GlorySoft_014
    ctrl.images = []; //GlorySoft_014
    ctrl.files = []; //GlorySoft_014
    ctrl.errors = {};
    ctrl.errorList = [];
    ctrl.serverError = '';
    ctrl.fileError = '';
    ctrl.sending = false;

    function getDomValue(id) {
        try {
            const el = $window.document.getElementById(id);
            return el ? String(el.value || '') : '';
        } catch (_error) {
            return '';
        }
    }

    const themeTexts = {
        Question: {
            placeholder: 'Кратко опишите ваш вопрос, артикул товара или детали обращения...',
            messageError: 'Опишите ваш вопрос, артикул товара или детали обращения.',
            shortEmpty: 'опишите задачу',
        },
        Offer: {
            placeholder: 'Опишите, что именно не работает, как проявляется неисправность и когда она появилась...',
            messageError: 'Опишите суть предложения.',
            shortEmpty: 'опишите задачу',
        },
        Abuse: {
            placeholder: 'Опишите, что именно не работает, как проявляется неисправность и когда она появилась...',
            messageError: 'Опишите суть проблемы.',
            shortEmpty: 'опишите задачу',
        },
        Thanks: {
            placeholder: 'Опишите, что именно не работает, как проявляется неисправность и когда она появилась...',
            messageError: 'Опишите неисправность и когда она появилась.',
            shortEmpty: 'опишите задачу',
        },
        KP: {
            placeholder: 'Опишите, что планируете закупить, объёмы и сроки',
            messageError: 'Опишите, что планируете закупить и в какие сроки.',
            shortEmpty: 'опишите задачу',
        },
    };

    ctrl.placeholder = function () {
        const texts = themeTexts[ctrl.curTheme] || themeTexts.Question;
        return texts.placeholder;
    };

    // Vadim_Dyl_39309162: фиксируем высоту описания по самому длинному тексту,
    // чтобы вкладки не прыгали при переключении типов обращения.
    let descriptionResizeTimer = null;

    function updateDescriptionMinHeight() {
        try {
            const doc = $window.document;
            const desc = doc.querySelector('.feedback-page .feedback-description');
            const text = desc ? desc.querySelector('.feedback-text') : null;
            const intro = text ? text.querySelector('.feedback-intro') : null;
            if (!desc || !text || !intro) {
                return;
            }
            const width = text.clientWidth;
            if (!width) {
                return;
            }
            const introHeight = intro.getBoundingClientRect().height;
            let maxBlockHeight = 0;
            const blocks = text.querySelectorAll('.static-block');
            for (const block of blocks) {
                const clone = block.cloneNode(true);
                clone.classList.remove('ng-hide');
                clone.removeAttribute('data-ng-show');
                clone.style.cssText =
                    `display:block;visibility:hidden;position:absolute;left:0;top:0;` + `width:${width}px;margin-top:10px;box-sizing:border-box;`;
                text.appendChild(clone);
                const blockHeight = clone.getBoundingClientRect().height;
                text.removeChild(clone);
                if (blockHeight > maxBlockHeight) {
                    maxBlockHeight = blockHeight;
                }
            }
            const total = Math.ceil(introHeight + (maxBlockHeight > 0 ? maxBlockHeight + 10 : 0));
            if (total > 0) {
                desc.style.minHeight = `${total}px`;
            }
        } catch (_error) {
            // не ломаем форму, если разметка ещё не готова
        }
    }

    function scheduleDescriptionHeight() {
        if (descriptionResizeTimer != null) {
            $timeout.cancel(descriptionResizeTimer);
        }
        descriptionResizeTimer = $timeout(updateDescriptionMinHeight, 50);
    }

    $timeout(updateDescriptionMinHeight, 0);
    $timeout(updateDescriptionMinHeight, 300);
    $timeout(updateDescriptionMinHeight, 1000);
    $timeout(updateDescriptionMinHeight, 2000);
    $window.addEventListener('resize', scheduleDescriptionHeight);
    $window.addEventListener('load', scheduleDescriptionHeight);
    try {
        if ($window.document.fonts && $window.document.fonts.ready) {
            $window.document.fonts.ready.then(scheduleDescriptionHeight);
        }
    } catch (_error) {
        // fonts.ready может быть недоступен
    }

    ctrl.switchTheme = function (val) {
        ctrl.curTheme = val;
        ctrl.clearErrors();
        ctrl.serverError = '';
        ctrl.fileError = '';
        $timeout(updateDescriptionMinHeight, 0);
        // Vadim_Dyl_39309162: сохраняем выбранный тип в адресе страницы
        try {
            if ($window.history && $window.history.replaceState) {
                const url = `${$window.location.pathname}?messagetype=${encodeURIComponent(val)}`;
                $window.history.replaceState(null, '', url);
            }
        } catch (_error) {
            // history может быть недоступен — не блокируем переключение
        }
    };

    ctrl.isSelectedTheme = function (val) {
        return ctrl.curTheme === val;
    };

    ctrl.clearError = function (key) {
        if (ctrl.errors[key]) {
            Reflect.deleteProperty(ctrl.errors, key);
            ctrl.rebuildErrorList();
        }
        if (key === 'file') {
            ctrl.fileError = '';
        }
        ctrl.serverError = '';
    };

    ctrl.clearErrors = function () {
        ctrl.errors = {};
        ctrl.errorList = [];
        ctrl.serverError = '';
        ctrl.fileError = '';
    };

    ctrl.rebuildErrorList = function () {
        const list = [];
        const keys = Object.keys(ctrl.errors);
        // порядок как в форме
        const order = ['message', 'items', 'orderDate', 'orderNumber', 'inn', 'name', 'companyName', 'email', 'phone', 'file'];
        order.concat(keys.filter((keyName) => order.indexOf(keyName) === -1)).forEach((key) => {
            const item = ctrl.errors[key];
            if (item) {
                list.push({ key, field: item.field, short: item.short });
            }
        });
        ctrl.errorList = list;
        const count = list.length;
        ctrl.summary = count ? `Форма не отправлена — проверьте ${count} ${plural(count, ['поле', 'поля', 'полей'])}` : '';
    };

    function addError(key, field, short, message) {
        if (!ctrl.errors[key]) {
            ctrl.errors[key] = { field, short, message };
        }
    }

    function validateEmail() {
        const email = String(ctrl.email || '').trim();
        if (!email) {
            addError('email', 'Электронная почта', 'не заполнено', 'Укажите электронную почту.');
        } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/u.test(email)) {
            addError('email', 'Электронная почта', 'проверьте адрес', 'Адрес должен быть в формате name@company.ru.');
        }
    }

    function validatePhone() {
        const phoneModel = String(ctrl.phone || '').trim();
        const phoneRaw = phoneModel || getDomValue('Phone');
        const phoneDigits = getDigits(phoneRaw);
        if (!phoneDigits || (!phoneModel && phoneDigits.length <= 1)) {
            addError('phone', 'Телефон', 'не заполнено', 'Укажите телефон.');
        } else if (phoneDigits.length < 11 || phoneDigits.length > 15) {
            addError('phone', 'Телефон', 'номер неполный', 'Введите номер полностью: 11 цифр с кодом страны.');
        }
    }

    function validateInn() {
        const innValue = String(ctrl.inn || '').trim();
        const innDigits = getDigits(ctrl.inn);
        if (!innValue) {
            addError('inn', 'ИНН', 'не заполнено', 'Укажите 10 цифр для юрлица или 12 — для ИП.');
        } else if ((innDigits.length !== 10 && innDigits.length !== 12) || innDigits !== innValue) {
            addError('inn', 'ИНН', 'нужно 10 или 12 цифр', 'Укажите 10 цифр для юрлица или 12 — для ИП.');
        }
    }

    function validateOrderDate() {
        const orderDate =
            ctrl.orderDate instanceof Date
                ? `${pad2(ctrl.orderDate.getDate())}.${pad2(ctrl.orderDate.getMonth() + 1)}.${ctrl.orderDate.getFullYear()}`
                : String(ctrl.orderDate || '').trim() || getDomValue('OrderDate');
        if (Number(ctrl.thanksType) === 0 && !/^\d{2}\.\d{2}\.\d{4}$/u.test(orderDate)) {
            addError('orderDate', 'Дата покупки', 'не заполнено', 'Укажите дату покупки.');
        }
    }

    function validateThemeFields(theme) {
        if (theme === 'Thanks') {
            validateOrderDate();
            if (Number(ctrl.customerType) === 1) {
                validateInn();
            }
        }
        if (theme === 'KP') {
            validateInn();
            if (!String(ctrl.companyName || '').trim()) {
                addError('companyName', 'Организация', 'не заполнено', 'Название организации нужно, чтобы подготовить КП.');
            }
        }
    }

    ctrl.validate = function () {
        ctrl.errors = {};
        ctrl.serverError = '';
        const texts = themeTexts[ctrl.curTheme] || themeTexts.Question;
        const theme = ctrl.curTheme;

        if (!String(ctrl.message || '').trim()) {
            addError('message', 'Ваше сообщение', texts.shortEmpty, texts.messageError);
        }
        if (!String(ctrl.name || '').trim()) {
            addError('name', 'Ваше имя', 'не заполнено', 'Укажите ваше имя.');
        }

        validateEmail();
        validatePhone();
        validateThemeFields(theme);

        ctrl.rebuildErrorList();
        return ctrl.errorList.length === 0;
    };

    ctrl.selectedImage = function (files) {
        //GlorySoft_014
        if (files && files.length) {
            for (const file of files) {
                ctrl.pushFiles(file);
            }
        }
    };

    ctrl.pushFiles = function (file) {
        //GlorySoft_014
        if (!file || !file.name) {
            return;
        }
        if (file.size > MAX_FILE_SIZE) {
            ctrl.fileError = `Файл «${file.name}» больше 10 МБ.`;
            return;
        }
        if (!hasExtension(file)) {
            ctrl.fileError = `Файл «${file.name}»: этот тип файла не подходит.`;
            return;
        }
        ctrl.fileError = '';
        ctrl.files.push(file);
        if (ctrl.errors.file) {
            delete ctrl.errors.file;
            ctrl.rebuildErrorList();
        }
    };

    ctrl.deleteImage = function (index) {
        //GlorySoft_014
        ctrl.files.splice(index, 1);
        ctrl.images.splice(index, 1);
        ctrl.fileError = '';
        if (ctrl.errors.file) {
            delete ctrl.errors.file;
            ctrl.rebuildErrorList();
        }
    };

    ctrl.formatFileSize = formatFileSize;

    ctrl.addReview = function (
        actionUrl,
        messageType,
        message,
        orderNumber,
        name,
        email,
        phone,
        inn,
        companyName,
        companyAddress,
        companyKpp,
        items,
        thanksType,
        orderDate,
        customerType,
        agreement,
        captchaCode,
        captchaSource,
        files,
        captchaToken,
    ) {
        //GlorySoft_044
        PubSub.publish('add_response');

        const headers = {};
        if (captchaToken) {
            headers['X-Yandex-Captcha-Token'] = captchaToken;
        }

        return Upload.upload({
            url: actionUrl,
            headers,
            data: {
                messageType,
                message,
                orderNumber,
                name,
                email,
                phone,
                inn,
                companyName,
                companyAddress,
                companyKpp,
                items,
                thanksType,
                orderDate,
                customerType,
                agree: agreement,
                captchaCode,
                captchaSource,
                files,
            },
        });
    };

    ctrl.submitFn = function (form, actionUrl) {
        //GlorySoft_014
        const files = (form.files || []).filter((file) => file && file.name);
        const orderDate =
            form.orderDate instanceof Date
                ? `${pad2(form.orderDate.getDate())}.${pad2(form.orderDate.getMonth() + 1)}.${form.orderDate.getFullYear()}`
                : form.orderDate;

        return ctrl
            .addReview(
                actionUrl,
                form.curTheme,
                form.message,
                form.orderNumber,
                form.name,
                form.email,
                form.phone,
                form.inn,
                form.companyName,
                form.companyAddress,
                form.companyKpp,
                form.items,
                form.thanksType,
                orderDate,
                form.customerType,
                form.agreement,
                form.captchaCode,
                form.captchaSource,
                files,
            )
            .then((response) => {
                const data = response.data || {};
                if (data.status !== 'succes') {
                    ctrl.serverError = data.error || 'Не удалось отправить обращение.';
                    toaster.pop('error', ctrl.serverError);
                    return $q.reject(data.error);
                }
                toaster.success('', $translate.instant('Js.Feedback.MessageSent'));
                $window.location = data.redirectTo || 'feedback/success';
                return data;
            });
    };

    function getCaptchaToken() {
        if ($injector.has('feedbackCaptchaService')) {
            const service = $injector.get('feedbackCaptchaService');
            if (service && typeof service.getToken === 'function') {
                return service.getToken().catch(() => null);
            }
        }
        return $q.resolve(null);
    }

    ctrl.submit = function () {
        //GlorySoft_014
        if (ctrl.sending) {
            return;
        }
        ctrl.submitted = true;
        // Маска телефона может не обновить ngModel при ручном вводе — берём значение из поля
        if (!String(ctrl.phone || '').trim()) {
            const domPhone = getDomValue('Phone');
            if (getDigits(domPhone).length >= 11) {
                ctrl.phone = domPhone;
            }
        }
        // Маска даты может не обновить ngModel при ручном вводе — берём значение из поля
        if (!ctrl.orderDate) {
            const domDate = getDomValue('OrderDate');
            if (/^\d{2}\.\d{2}\.\d{4}$/u.test(domDate)) {
                ctrl.orderDate = domDate;
            }
        }
        if (!ctrl.validate()) {
            return;
        }

        ctrl.sending = true;
        ctrl.files = ctrl.files.filter((file) => file && file.name);

        const defer = $q.defer();
        const captchaExist = typeof CaptchaSource !== 'undefined' && CaptchaSource !== null;

        if (captchaExist) {
            CaptchaSource.InputId = 'CaptchaCode';
            ctrl.captchaCode = CaptchaSource.GetInputElement().value;
            ctrl.captchaSource = CaptchaSource.InstanceId;

            $http.get(`${CaptchaSource.ValidationUrl}&i=${CaptchaSource.GetInputElement().value}`).then((result) => {
                if (result.data === true) {
                    $timeout(() => {
                        CaptchaSource.ReloadImage();
                    }, 1000);
                    CaptchaSource.GetInputElement().value = '';
                    defer.resolve();
                } else {
                    ctrl.sending = false;
                    ctrl.serverError = $translate.instant('Js.Captcha.Wrong');
                    toaster.pop('error', ctrl.serverError);
                    defer.reject(ctrl.serverError);
                }
            });
        } else {
            defer.resolve();
        }

        defer.promise
            .then(() =>
                getCaptchaToken()
                    .then((token) =>
                        ctrl.addReview(
                            'feedback/feedbackForm',
                            ctrl.curTheme,
                            ctrl.message,
                            ctrl.orderNumber,
                            ctrl.name,
                            ctrl.email,
                            ctrl.phone,
                            ctrl.inn,
                            ctrl.companyName,
                            ctrl.companyAddress,
                            ctrl.companyKpp,
                            ctrl.items,
                            ctrl.thanksType,
                            ctrl.orderDate instanceof Date
                                ? `${pad2(ctrl.orderDate.getDate())}.${pad2(ctrl.orderDate.getMonth() + 1)}.${ctrl.orderDate.getFullYear()}`
                                : ctrl.orderDate,
                            ctrl.customerType,
                            ctrl.agreement,
                            ctrl.captchaCode,
                            ctrl.captchaSource,
                            ctrl.files,
                            token,
                        ),
                    )
                    .then((response) => {
                        const data = (response && response.data) || {};
                        if (data.status !== 'succes') {
                            ctrl.sending = false;
                            ctrl.serverError = data.error || 'Не удалось отправить обращение.';
                            toaster.pop('error', ctrl.serverError);
                            return $q.reject(data.error);
                        }
                        toaster.success('', $translate.instant('Js.Feedback.MessageSent'));
                        return ctrl.formReset().then(() => {
                            $window.location = data.redirectTo || 'feedback/success';
                        });
                    }),
            )
            .catch(() => {
                ctrl.sending = false;
            });
    };

    ctrl.processCompany = function (item) {
        //GlorySoft_014
        if (ctrl.timerProcessCompany) {
            $timeout.cancel(ctrl.timerProcessCompany);
        }

        ctrl.timerProcessCompany = $timeout(
            () => {
                if (item && item.CompanyData) {
                    ctrl.companyName = item.CompanyData.CompanyName;
                    ctrl.inn = item.CompanyData.INN;
                    ctrl.companyAddress = item.CompanyData.LegalAddress;
                    ctrl.companyKpp = item.CompanyData.KPP;
                    ctrl.clearError('inn');
                    ctrl.clearError('companyName');
                }
            },
            item ? 0 : 700,
        );
        return ctrl.timerProcessCompany;
    };

    ctrl.fillItemsFromBasket = function () {
        //GlorySoft_014
        $http.post('feedback/FillItemsFromBasket').then((response) => {
            const result = response.data;
            if (result.result !== true) {
                toaster.pop('error', result.errors[0]);
            } else {
                ctrl.items = result.obj;
            }
        });
    };

    ctrl.formReset = function () {
        //GlorySoft_014
        ctrl.message = '';
        ctrl.orderNumber = '';
        ctrl.items = '';
        ctrl.files = [];
        return $q.resolve();
    };
}

export default FeedbackCtrl;
