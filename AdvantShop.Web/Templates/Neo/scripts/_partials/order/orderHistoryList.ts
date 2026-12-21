// Vadim_Dyl_398266929: T-26 — модель списка истории заказов (табы, статус-бейдж, сроки, трек).

export type OrderHistoryTabKey = 'all' | 'wait' | 'work' | 'done';

export interface OrderHistoryTab {
    key: OrderHistoryTabKey;
    label: string;
}

export const ORDER_HISTORY_TABS: OrderHistoryTab[] = [
    { key: 'all', label: 'Все' },
    { key: 'wait', label: 'Ожидают оплаты' },
    { key: 'work', label: 'В работе' },
    { key: 'done', label: 'Завершённые' },
];

function getOrders(items: any): any[] {
    return items && Array.isArray(items.Orders) ? items.Orders : [];
}

export function getOrdersByTab(items: any, tab: OrderHistoryTabKey): any[] {
    const orders = getOrders(items);
    if (tab === 'all') {
        return orders;
    }
    return orders.filter((order) => order && order.Group === tab);
}

export function countOrdersByTab(items: any, tab: OrderHistoryTabKey): number {
    return getOrdersByTab(items, tab).length;
}

// Формат срока из OrderAdditionalData ("21.12.2026 17:59:59") → "21.12.26 17:59".
export function formatKeepFreeUntil(value?: string | null): string {
    if (!value) {
        return '';
    }
    const match = /^(\d{2})\.(\d{2})\.(\d{4})(?:[ T](\d{2}):(\d{2}))?/.exec(value.trim());
    if (match) {
        const date = `${match[1]}.${match[2]}.${match[3].slice(-2)}`;
        return match[4] ? `${date} ${match[4]}:${match[5]}` : date;
    }
    return value;
}

function parseHexColor(color: string): number[] | null {
    const hex = color.trim().replace(/^#/, '');
    if (hex.length === 3) {
        return [0, 1, 2].map((i) => parseInt(hex.charAt(i) + hex.charAt(i), 16));
    }
    if (hex.length === 6) {
        const value = parseInt(hex, 16);
        if (!isNaN(value)) {
            return [(value >> 16) & 255, (value >> 8) & 255, value & 255];
        }
    }
    return null;
}

function mixColor(from: number[], to: number[], toWeight: number): number[] {
    return from.map((channel, i) => Math.round(channel * (1 - toWeight) + to[i] * toWeight));
}

function toHexColor(rgb: number[]): string {
    return '#' + rgb.map((channel) => channel.toString(16).padStart(2, '0')).join('');
}

// Цвет статуса из настроек (OrderStatus.Color) → пастельный фон и тёмный текст как в макете.
export function getStatusBadgeStyle(color?: string | null): { [key: string]: string } {
    const rgb = color ? parseHexColor(color) : null;
    if (!rgb) {
        return { 'background-color': '#e6e6e6', color: '#6b6b6b' };
    }
    const background = mixColor(rgb, [255, 255, 255], 0.65);
    const text = mixColor(rgb, [0, 0, 0], 0.45);
    return { 'background-color': toHexColor(background), color: toHexColor(text) };
}

export function getProductsLimit(windowWidth: number): number {
    return windowWidth <= 1098 ? 3 : 5;
}

function copyTextFallback(text: string, $window: any): Promise<void> {
    return new Promise((resolve, reject) => {
        try {
            const textarea = $window.document.createElement('textarea');
            textarea.value = text;
            textarea.setAttribute('readonly', '');
            textarea.style.position = 'fixed';
            textarea.style.opacity = '0';
            $window.document.body.appendChild(textarea);
            textarea.select();
            const copied = $window.document.execCommand('copy');
            $window.document.body.removeChild(textarea);
            copied ? resolve() : reject(new Error('copy failed'));
        } catch (e) {
            reject(e);
        }
    });
}

export function copyTextToClipboard(text: string, $window: any): Promise<void> {
    const navigator = $window.navigator;
    if (navigator && navigator.clipboard && navigator.clipboard.writeText) {
        return navigator.clipboard.writeText(text).catch(() => copyTextFallback(text, $window));
    }
    return copyTextFallback(text, $window);
}

export function attachOrderListHelpers(ctrl: any, $timeout: any, $window: any): void {
    if (!ctrl.orderTabs) {
        ctrl.orderTabs = ORDER_HISTORY_TABS;
    }
    if (!ctrl.activeOrderTab) {
        ctrl.activeOrderTab = 'all';
    }
    if (ctrl.copiedTrack === undefined) {
        ctrl.copiedTrack = null;
    }

    ctrl.getTabCount = (tab: OrderHistoryTabKey) => countOrdersByTab(ctrl.items, tab);
    ctrl.filteredOrders = () => getOrdersByTab(ctrl.items, ctrl.activeOrderTab);
    ctrl.setOrderTab = (tab: OrderHistoryTabKey) => {
        ctrl.activeOrderTab = tab;
    };
    ctrl.statusBadgeStyle = (item: any) => getStatusBadgeStyle(item && item.StatusColor);
    ctrl.formatKeepFreeUntil = (value?: string | null) => formatKeepFreeUntil(value);
    ctrl.productsLimit = () => getProductsLimit($window.innerWidth);

    ctrl.copyTrack = (item: any, event: any) => {
        if (!item || !item.TrackNumber) {
            return;
        }
        if (event) {
            event.stopPropagation();
        }
        const trackNumber = item.TrackNumber;
        const orderNumber = item.OrderNumber;
        copyTextToClipboard(trackNumber, $window)
            .then(() => {
                $timeout(() => {
                    ctrl.copiedTrack = orderNumber;
                    $timeout(() => {
                        if (ctrl.copiedTrack === orderNumber) {
                            ctrl.copiedTrack = null;
                        }
                    }, 1500);
                });
            })
            .catch(() => {});
    };
}
