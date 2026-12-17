/**
 * Яндекс SmartCaptcha (невидимая) для шаблона Neo (desktop + mobile).
 *
 * Клиентская часть живёт в шаблоне, серверная — в модуле AdvantShop.Module.YandexSmartCaptcha.
 * Регистрация: перед POST user/registration получает невидимый токен и добавляет
 * заголовок X-Yandex-Captcha-Token; BotDetect-капча на форме скрывается.
 * Вход: после N неудач сервер сообщает isNeedShowAuthCaptcha/isNeedShowSendCodeCaptcha;
 * вместо BotDetect-модалки запрашивается невидимый токен (ставится в заголовок следующего
 * запроса, одноразовый).
 * При выключенном модуле ничего не подменяется и captcha.js не загружается.
 */
const moduleName = 'yandexCaptcha';

// Абсолютный URL с origin: в партнёрском приложении интерцептор $http добавляет к относительным путям base href /partners/.
const CONFIG_URL =
    (typeof window !== 'undefined' && window.location && window.location.origin
        ? window.location.origin
        : '') + '/module/yandexsmartcaptcha/getConfig';
const SCRIPT_URL =
    'https://smartcaptcha.cloud.yandex.ru/captcha.js?render=onload&onload=__advYandexCaptchaOnload';
const HEADER_NAME = 'X-Yandex-Captcha-Token';
const FORM_FIELD_NAME = 'YandexCaptchaToken';

const PLACE_ENDPOINTS = [
    { suffix: 'user/registration', place: 'registration' },
    { suffix: 'reviews/add', place: 'reviews' },
    { suffix: 'checkout/checkoutbuyinoneclick', place: 'buyinoneclick' },
    { suffix: 'checkout/checkoutpreorder', place: 'preorder' },
    { suffix: 'smsconfirmationclient/sendcode', place: 'sms' },
    { suffix: 'smsconfirmationclient/sendsmscode', place: 'sms' },
];

const FORM_PLACES = [
    { match: 'checkout/indexpost', place: 'checkout' },
    { match: 'giftcertificate', place: 'gift' },
    { match: 'preorder/preorderindex', place: 'preorder' },
];

const AUTH_SUFFIXES = [
    'user/authorizationdata',
    'user/emaillogin',
    'user/sendcode',
    'user/confirmcode',
    'user/sendemailcode',
    'user/confirmemailcode',
];

function normalizePath(url) {
    return String(url || '')
        .split('?')[0]
        .toLowerCase();
}

function pathMatches(url, suffix) {
    const path = normalizePath(url);
    return path === suffix || path.endsWith('/' + suffix);
}

function placeForRequest(url) {
    for (let i = 0; i < PLACE_ENDPOINTS.length; i++) {
        if (pathMatches(url, PLACE_ENDPOINTS[i].suffix)) {
            return PLACE_ENDPOINTS[i].place;
        }
    }
    return null;
}

function isAuthRequest(url) {
    return AUTH_SUFFIXES.some((suffix) => pathMatches(url, suffix));
}

class YandexCaptchaService {
    /* @ngInject */
    constructor($q, $http, $window, $timeout) {
        this.$q = $q;
        this.$http = $http;
        this.$window = $window;
        this.$timeout = $timeout;

        this.configPromise = null;
        this.config = null;
        this.scriptPromise = null;
        this.widgets = {};
        this.loginToken = null;
    }

    getConfig() {
        if (!this.configPromise) {
            this.configPromise = this.$http
                .get(CONFIG_URL)
                .then((response) => {
                    this.config = response.data || {};
                    return this.config;
                })
                .catch(() => {
                    this.config = {};
                    return this.config;
                });
        }
        return this.configPromise;
    }

    isRegistrationEnabled() {
        return this.getConfig().then((cfg) => {
            const place = cfg && cfg.places ? cfg.places.registration : null;
            return !!(cfg && cfg.enabled && cfg.siteKey && place && place.enabled);
        });
    }

    isLoginEnabled() {
        return this.getConfig().then(
            (cfg) => !!(cfg && cfg.enabled && cfg.siteKey && cfg.login),
        );
    }

    _getAttempts(place) {
        try {
            return (
                parseInt(
                    this.$window.sessionStorage.getItem('advYandexCaptcha:attempts:' + place) ||
                        '0',
                    10,
                ) || 0
            );
        } catch (e) {
            return 0;
        }
    }

    _setAttempts(place, value) {
        try {
            this.$window.sessionStorage.setItem(
                'advYandexCaptcha:attempts:' + place,
                String(value),
            );
        } catch (e) {
            // sessionStorage может быть недоступен — не блокируем работу
        }
    }

    _loadScript() {
        if (this.scriptPromise) {
            return this.scriptPromise;
        }
        if (this.$window.smartCaptcha) {
            this.scriptPromise = this.$q.resolve();
            return this.scriptPromise;
        }

        const deferred = this.$q.defer();
        this.$window.__advYandexCaptchaOnload = () => deferred.resolve();

        const script = this.$window.document.createElement('script');
        script.src = SCRIPT_URL;
        script.async = true;
        script.defer = true;
        script.onerror = () => deferred.reject(new Error('captcha script load error'));
        this.$window.document.head.appendChild(script);

        this.scriptPromise = deferred.promise;
        return this.scriptPromise;
    }

    _ensureWidget(place, cfg) {
        let state = this.widgets[place];
        if (!state) {
            state = this.widgets[place] = { id: null, pending: [], promise: null };
        }
        if (state.promise) {
            return state.promise;
        }

        state.promise = this._loadScript()
            .then(() => this.getConfig())
            .then((config) => {
                const sc = this.$window.smartCaptcha;
                if (!sc) {
                    throw new Error('smartCaptcha is not available');
                }

                const doc = this.$window.document;
                let container = doc.getElementById('adv-yandex-captcha-' + place);
                if (!container) {
                    container = doc.createElement('div');
                    container.id = 'adv-yandex-captcha-' + place;
                    container.style.cssText =
                        'position:absolute;left:-9999px;top:-9999px;width:1px;height:1px;overflow:hidden;';
                    doc.body.appendChild(container);
                }

                state.id = sc.render(container, {
                    sitekey: config.siteKey,
                    invisible: true,
                    callback: (token) => this._flushPending(place, token || null),
                });

                if (typeof sc.subscribe === 'function' && state.id !== null && state.id !== undefined) {
                    try {
                        sc.subscribe(state.id, 'success', (token) =>
                            this._flushPending(place, token || null),
                        );
                    } catch (e) {
                        // подписка необязательна
                    }
                }

                return state.id;
            });

        return state.promise;
    }

    _flushPending(place, token) {
        const state = this.widgets[place];
        if (!state || !state.pending.length) {
            return;
        }
        const pending = state.pending;
        state.pending = [];
        pending.forEach((resolve) => resolve(token || null));
    }

    _execute(place) {
        return this.getConfig().then((cfg) => {
            if (!cfg || !cfg.enabled || !cfg.siteKey) {
                return null;
            }
            return this._ensureWidget(place, cfg)
                .then(
                    () =>
                        this.$q((resolve) => {
                            const state = this.widgets[place];
                            const sc = this.$window.smartCaptcha;
                            let settled = false;
                            const settle = (token) => {
                                if (settled) {
                                    return;
                                }
                                settled = true;
                                resolve(token || null);
                            };

                            state.pending.push(settle);
                            this.$timeout(() => settle(null), 60000);

                            try {
                                if (typeof sc.reset === 'function') {
                                    sc.reset(state.id);
                                }
                            } catch (e) {
                                // reset необязателен
                            }

                            try {
                                const result = sc.execute(state.id);
                                if (result && typeof result.then === 'function') {
                                    result.then(
                                        (token) => this._flushPending(place, token || null),
                                        () => this._flushPending(place, null),
                                    );
                                }
                            } catch (e) {
                                this._flushPending(place, null);
                            }
                        }),
                )
                .catch(() => null);
        });
    }

    requirePlaceToken(placeName) {
        return this.getConfig().then((cfg) => {
            const place = cfg && cfg.places ? cfg.places[placeName] : null;
            if (!cfg || !cfg.enabled || !cfg.siteKey || !place || !place.enabled) {
                return null;
            }

            const attempts = place.attempts || 0;
            if (attempts > 0 && this._getAttempts(placeName) < attempts) {
                this._setAttempts(placeName, this._getAttempts(placeName) + 1);
                return null;
            }

            return this._execute(placeName);
        });
    }

    requireRegistrationToken() {
        return this.requirePlaceToken('registration');
    }

    captchaRequired(type) {
        const url =
            type === 'sendCode'
                ? '/user/isNeedShowSendCodeCaptcha'
                : '/user/isNeedShowAuthCaptcha';
        return this.$http
            .get(url)
            .then((response) => !!(response.data && response.data.obj === true))
            .catch(() => false);
    }

    requestLoginToken() {
        return this.isLoginEnabled().then((enabled) => {
            if (!enabled) {
                return null;
            }
            return this._execute('login').then((token) => {
                this.loginToken = token || null;
                return this.loginToken;
            });
        });
    }

    consumeLoginToken() {
        const token = this.loginToken;
        this.loginToken = null;
        return token;
    }
}

YandexCaptchaService.$inject = ['$q', '$http', '$window', '$timeout'];

function yandexCaptchaInterceptor($injector) {
    return {
        request(config) {
            const url = config.url || '';
            const place = placeForRequest(url);

            if (place) {
                const service = $injector.get('yandexCaptchaService');
                return service.requirePlaceToken(place).then(
                    (token) => {
                        if (token) {
                            config.headers = config.headers || {};
                            config.headers[HEADER_NAME] = token;
                        }
                        return config;
                    },
                    () => config,
                );
            }

            if (isAuthRequest(url)) {
                const service = $injector.get('yandexCaptchaService');
                const token = service.consumeLoginToken();
                if (token) {
                    config.headers = config.headers || {};
                    config.headers[HEADER_NAME] = token;
                }
            }

            return config;
        },
    };
}

yandexCaptchaInterceptor.$inject = ['$injector'];

function patchCaptchaService($injector) {
    if (!$injector.has('captchaService')) {
        return;
    }

    const captchaService = $injector.get('captchaService');
    const service = $injector.get('yandexCaptchaService');
    const original = captchaService.confirmIfExist;

    if (typeof original !== 'function' || original.__yandexPatched) {
        return;
    }

    const wrapped = function (type) {
        return service.isLoginEnabled().then((enabled) => {
            if (!enabled) {
                return original.call(captchaService, type);
            }
            return service.captchaRequired(type).then((required) => {
                if (!required) {
                    return null;
                }
                return service.requestLoginToken().then(() => null);
            });
        });
    };
    wrapped.__yandexPatched = true;
    captchaService.confirmIfExist = wrapped;
}

function patchRegistrationService($injector) {
    if (!$injector.has('registrationService')) {
        return;
    }

    const registrationService = $injector.get('registrationService');
    const service = $injector.get('yandexCaptchaService');

    if (registrationService.__yandexPatched) {
        return;
    }

    const originalInitCaptcha = registrationService.initCaptcha;
    const originalCheckCaptcha = registrationService.checkCaptcha;

    registrationService.initCaptcha = function (ngModel) {
        return service.isRegistrationEnabled().then((enabled) => {
            if (enabled) {
                return null;
            }
            return originalInitCaptcha.call(registrationService, ngModel);
        });
    };

    registrationService.checkCaptcha = function () {
        return service.isRegistrationEnabled().then((enabled) => {
            if (enabled) {
                return undefined;
            }
            return originalCheckCaptcha.call(registrationService);
        });
    };

    registrationService.__yandexPatched = true;
}

function matchFormPlace(form, $window) {
    const action = String(form.getAttribute('action') || '').toLowerCase();
    const page = String(($window.location && $window.location.pathname) || '').toLowerCase();

    for (let i = 0; i < FORM_PLACES.length; i++) {
        if (action.indexOf(FORM_PLACES[i].match) !== -1) {
            return FORM_PLACES[i].place;
        }
    }

    if (action.indexOf('account/registration') !== -1 && page.indexOf('/partners') !== -1) {
        return 'other';
    }

    return null;
}

function setHiddenFormField(doc, form, name, value) {
    let el = form.querySelector('input[name="' + name + '"]');
    if (!el) {
        el = doc.createElement('input');
        el.type = 'hidden';
        el.name = name;
        form.appendChild(el);
    }
    el.value = value;
}

function attachFormHook($injector, $window) {
    if (!$window || !$window.document || !$window.HTMLFormElement) {
        return;
    }

    const proto = $window.HTMLFormElement.prototype;
    const nativeSubmit = proto.submit;
    if (typeof nativeSubmit !== 'function' || nativeSubmit.__yandexHooked) {
        return;
    }

    const service = $injector.get('yandexCaptchaService');

    const submitWithCaptcha = function (form, place) {
        if (form.__yandexCaptchaSubmitting) {
            return;
        }
        form.__yandexCaptchaSubmitting = true;

        service.requirePlaceToken(place).then(
            (token) => {
                if (token) {
                    setHiddenFormField(form.ownerDocument, form, FORM_FIELD_NAME, token);
                }
                nativeSubmit.call(form);
            },
            () => {
                nativeSubmit.call(form);
            },
        );
    };

    const hookedSubmit = function () {
        const place = matchFormPlace(this, $window);
        if (place) {
            submitWithCaptcha(this, place);
            return;
        }
        return nativeSubmit.apply(this, arguments);
    };
    hookedSubmit.__yandexHooked = true;
    proto.submit = hookedSubmit;

    $window.document.addEventListener(
        'submit',
        function (event) {
            const form = event.target;
            if (!form || form.tagName !== 'FORM') {
                return;
            }
            const place = matchFormPlace(form, $window);
            if (!place) {
                return;
            }
            event.preventDefault();
            submitWithCaptcha(form, place);
        },
        true,
    );
}

angular
    .module(moduleName, [])
    .factory('yandexCaptchaService', YandexCaptchaService)
    .factory('yandexCaptchaInterceptor', yandexCaptchaInterceptor)
    .config([
        '$httpProvider',
        function ($httpProvider) {
            $httpProvider.interceptors.push('yandexCaptchaInterceptor');
        },
    ])
    .run([
        '$injector',
        '$window',
        function ($injector, $window) {
            patchCaptchaService($injector);
            patchRegistrationService($injector);
            attachFormHook($injector, $window);
        },
    ]);

export default moduleName;
