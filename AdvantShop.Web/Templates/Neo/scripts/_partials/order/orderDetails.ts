// Vadim_Dyl_398328878: T-27 — хелперы страницы «Заказ подробно» (макет «Модерн»).
import { copyTextToClipboard, formatKeepFreeUntil, getStatusBadgeStyle } from './orderHistoryList';

export function getInitials(name?: string | null): string {
    if (!name) {
        return '';
    }
    const parts = name.trim().split(/\s+/).filter((part) => part.length > 0);
    if (parts.length === 0) {
        return '';
    }
    return (parts[0].charAt(0) + (parts.length > 1 ? parts[1].charAt(0) : '')).toUpperCase();
}

export function getCustomerAddressLine(details: any): string {
    const info = details && details.ShippingInfo;
    if (!info) {
        return '';
    }
    return [info.Zip, info.Country, info.Region, info.District, info.City]
        .map((part) => (part == null ? '' : String(part).trim()))
        .filter((part) => part.length > 0 && part !== '-')
        .join(', ');
}

export function getRecipientName(details: any): string {
    if (!details) {
        return '';
    }
    if (details.OrderRecipient && details.OrderRecipient.FullName) {
        return details.OrderRecipient.FullName;
    }
    return (details.ShippingInfo && details.ShippingInfo.Name) || '';
}

export function getRecipientPhone(details: any): string {
    if (!details) {
        return '';
    }
    if (details.OrderRecipient && details.OrderRecipient.Phone) {
        return details.OrderRecipient.Phone;
    }
    return details.CustomerPhone || '';
}

export function attachOrderDetailsHelpers(ctrl: any, $timeout: any, $window: any): void {
    if (!ctrl) {
        return;
    }

    ctrl.copiedDetailsTrack = false;

    ctrl.detailsBadgeStyle = () => getStatusBadgeStyle(ctrl.orderDetails && ctrl.orderDetails.StatusColor);
    ctrl.formatKeepFreeUntil = (value?: string | null) => formatKeepFreeUntil(value);
    ctrl.getManagerInitials = () => getInitials(ctrl.orderDetails && ctrl.orderDetails.ManagerName);
    ctrl.getShippingAddressLine = () => getCustomerAddressLine(ctrl.orderDetails);
    ctrl.getRecipientName = () => getRecipientName(ctrl.orderDetails);
    ctrl.getRecipientPhone = () => getRecipientPhone(ctrl.orderDetails);

    ctrl.copyDetailsTrack = (details: any, event: any) => {
        if (!details || !details.TrackNumber) {
            return;
        }
        if (event) {
            event.stopPropagation();
        }
        copyTextToClipboard(details.TrackNumber, $window)
            .then(() => {
                $timeout(() => {
                    ctrl.copiedDetailsTrack = true;
                    $timeout(() => {
                        ctrl.copiedDetailsTrack = false;
                    }, 1500);
                });
            })
            .catch(() => {});
    };
}
