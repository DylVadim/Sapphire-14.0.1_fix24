/**
 * Vadim_Dyl_39309162: невидимая Яндекс SmartCaptcha для страницы обратной связи.
 * Работает через модуль AdvantShop.Module.YandexSmartCaptcha (T-11): конфиг
 * /module/yandexsmartcaptcha/getConfig, место feedback. Если модуль выключен
 * или место feedback неактивно — ничего не делает, остаётся штатная BotDetect.
 */
const moduleName = 'feedbackCaptcha';

const CONFIG_URL = '/module/yandexsmartcaptcha/getConfig';
const SCRIPT_URL =
    'https://smartcaptcha.cloud.yandex.ru/captcha.js?render=onload&onload=__advFeedbackCaptchaOnload';

function isFeedbackPage() {
    try {
        const path = String(window.location.pathname || '').replace(/\/+$/, '').toLowerCase();
        return /(^|\/)feedback$/.test(path);
    } catch (e) {
        return false;
    }
}

class FeedbackCaptchaService {
    /* @ngInject */
    constructor($q, $http, $window, $timeout) {
        this.$q = $q;
        this.$http = $http;
        this.$window = $window;
        this.$timeout = $timeout;

        this.configPromise = null;
        this.config = null;
        this.scriptPromise = null;
        this.widgetId = null;
        this.widgetPromise = null;
        this.pending = [];
    }

    getConfig() {
        if (!isFeedbackPage()) {
            return this.$q.resolve({});
        }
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

    _isEnabled(cfg) {
        const place = cfg && cfg.places ? cfg.places.feedback : null;
        return !!(cfg && cfg.enabled && cfg.siteKey && place && place.enabled);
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
        this.$window.__advFeedbackCaptchaOnload = () => deferred.resolve();
        const script = this.$window.document.createElement('script');
        script.src = SCRIPT_URL;
        script.async = true;
        script.defer = true;
        script.onerror = () => deferred.reject(new Error('captcha script load error'));
        this.$window.document.head.appendChild(script);
        this.scriptPromise = deferred.promise;
        return this.scriptPromise;
    }

    _ensureWidget(cfg) {
        if (this.widgetPromise) {
            return this.widgetPromise;
        }
        this.widgetPromise = this._loadScript()
            .then(() => {
                const sc = this.$window.smartCaptcha;
                if (!sc) {
                    throw new Error('smartCaptcha is not available');
                }
                const doc = this.$window.document;
                let container = doc.getElementById('adv-feedback-captcha');
                if (!container) {
                    container = doc.createElement('div');
                    container.id = 'adv-feedback-captcha';
                    container.style.cssText =
                        'position:absolute;left:-9999px;top:-9999px;width:1px;height:1px;overflow:hidden;';
                    doc.body.appendChild(container);
                }
                this.widgetId = sc.render(container, {
                    sitekey: cfg.siteKey,
                    invisible: true,
                    callback: (token) => this._flush(token || null),
                });
                if (typeof sc.subscribe === 'function' && this.widgetId !== null && this.widgetId !== undefined) {
                    try {
                        sc.subscribe(this.widgetId, 'success', (token) => this._flush(token || null));
                    } catch (e) {
                        // подписка необязательна
                    }
                }
                return this.widgetId;
            });
        return this.widgetPromise;
    }

    _flush(token) {
        if (!this.pending.length) {
            return;
        }
        const pending = this.pending;
        this.pending = [];
        pending.forEach((settle) => settle(token || null));
    }

    getToken() {
        if (!isFeedbackPage()) {
            return this.$q.resolve(null);
        }
        return this.getConfig().then((cfg) => {
            if (!this._isEnabled(cfg)) {
                return null;
            }
            return this._ensureWidget(cfg)
                .then(
                    () =>
                        this.$q((resolve) => {
                            const sc = this.$window.smartCaptcha;
                            let settled = false;
                            const settle = (token) => {
                                if (settled) {
                                    return;
                                }
                                settled = true;
                                resolve(token || null);
                            };
                            this.pending.push(settle);
                            this.$timeout(() => settle(null), 60000);
                            try {
                                if (typeof sc.reset === 'function') {
                                    sc.reset(this.widgetId);
                                }
                            } catch (e) {
                                // reset необязателен
                            }
                            try {
                                const result = sc.execute(this.widgetId);
                                if (result && typeof result.then === 'function') {
                                    result.then(
                                        (token) => this._flush(token || null),
                                        () => this._flush(null),
                                    );
                                }
                            } catch (e) {
                                this._flush(null);
                            }
                        }),
                )
                .catch(() => null);
        });
    }
}

FeedbackCaptchaService.$inject = ['$q', '$http', '$window', '$timeout'];

angular
    .module(moduleName, [])
    .factory('feedbackCaptchaService', FeedbackCaptchaService);

export default moduleName;
