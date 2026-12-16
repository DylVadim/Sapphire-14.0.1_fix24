$(document).ready(function () {

    $(document).on('click', '.order-history-body-item-row, .order-history-list__item', function () {

        var waitInterval = setInterval(function () {
            var orderNumElem = $('.order-history-details-header-hidden');/*GlorySoft_038 .order-history-details-header-selected*/
            if (orderNumElem.length > 0) {
                clearInterval(waitInterval);

                var orderNumElemText = orderNumElem.text();
                if (orderNumElemText !== undefined && orderNumElemText !== null) {
                    //var orderId = Number(orderNumElemText.replace(/\D+/g, ''));
                    var orderNumber = orderNumElemText;//GlorySoft_038 .slice(1);

                    var button = '<div style="padding-top: 5px;"><span class="btn-c"><a class="btn btn-confirm btn-small" href="addrepeatorder/' + orderNumber + '" target="_blank">Повторить заказ</a></span></div>';
                    var rightBlock = $('.order-history-details-info-block');
                                        
                    var button2 = '<div style="padding-top: 5px;"><span class="btn-c"><a class="btn btn-confirm btn-small" href="feedback?messagetype=abuse&ordernumber=' + orderNumber + '" target="_blank">Оформить претензию</a></span></div>';//GlorySoft_038

                    if (rightBlock.length > 0) {
                        rightBlock.last().append(button);
                        rightBlock.last().append(button2);//GlorySoft_038
                    }
                }
            }

        }, 500);
    });

});