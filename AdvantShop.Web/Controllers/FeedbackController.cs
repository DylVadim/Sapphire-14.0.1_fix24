using AdvantShop.Configuration;
using AdvantShop.Core.Common.Extensions;
using AdvantShop.Customers;
using AdvantShop.Helpers;
using AdvantShop.Mails;
using AdvantShop.ViewModel.Feedback;
using AdvantShop.Web.Infrastructure.Controllers;
using System.Web;
using System.Web.Mvc;
using AdvantShop.Core.Services.Crm;
using AdvantShop.Core.Services.Orders;
using AdvantShop.Orders;
using AdvantShop.Saas;
using AdvantShop.Core.Services.Mails;
using AdvantShop.Repository;
using AdvantShop.Core.Modules;
using AdvantShop.Core.Services.Configuration;
using AdvantShop.Models.User;
using AdvantShop.Web.Infrastructure.Filters;
using System.Collections.Generic;
using System;
using System.IO;
using AdvantShop.Extensions;
using AdvantShop.Handlers.Checkout;
using System.Threading.Tasks;
using System.Linq;

namespace AdvantShop.Controllers
{
    public class FeedbackController : BaseClientController
    {
        // Vadim_Dyl_39309162: ограничения вложений формы обратной связи
        private const long MaxFeedbackFileSize = 10 * 1024 * 1024;
        private static readonly string[] AllowedFeedbackExtensions =
        {
            ".pdf", ".doc", ".docx", ".xls", ".xlsx",
            ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp", ".heic",
            ".mp4", ".mov", ".avi", ".webm", ".mkv", ".m4v", ".3gp"
        };

        [AccessByChannel(EProviderSetting.StoreActive)]
        public ActionResult Index(FeedbackType messageType = FeedbackType.Question,/*GlorySoft_029*/ string orderNumber = null)
        {
            var model = new FeedbackViewModel() { MessageType = messageType, Secret = "secret"};

            var customer = CustomerContext.CurrentCustomer;
            if (customer.RegistredUser)
            {
                model.Email = customer.EMail;
                model.Phone = customer.Phone;
                model.Name = customer.GetShortName();
                model.Agree = customer.IsAgreeForPromotionalNewsletter;

                //GlorySoft_029
                model.OrderNumber = orderNumber;
                if (customer.CustomerType == CustomerType.LegalEntity)
                {
                    var customerFields = CustomerFieldService.GetCustomerFieldsWithValue(customer.Id)
                    .Where(x => (x.ShowInRegistration || x.ShowInCheckout || x.Enabled) &&
                                (x.CustomerType == customer.CustomerType || x.CustomerType == CustomerType.All))
                    .Where(x => (x.ValueDateFormat ?? x.Value).IsNotEmpty()).ToList();
                    if (customerFields != null)
                    {
                        CustomerFieldWithValue inn = null, org = null, kpp = null;
                        inn = customerFields.FirstOrDefault(x => x.FieldAssignment == CustomerFieldAssignment.INN);
                        org = customerFields.FirstOrDefault(x => x.FieldAssignment == CustomerFieldAssignment.CompanyName);
                        kpp = customerFields.FirstOrDefault(x => x.FieldAssignment == CustomerFieldAssignment.KPP);
                        model.INN = inn != null ? inn.Value : "";
                        model.CompanyName = org != null ? org.Value : "";
                        model.CompanyKPP = kpp != null ? kpp.Value : "";
                    }
                }
            }

            SetNgController(NgControllers.NgControllersTypes.FeedbackCtrl);
            SetMetaInformation(T("Feedback.Index.FeedbackHeader"));

            return View(model);
        }

        [HttpPost, ValidateJsonAntiForgeryToken]
        public async Task<JsonResult>/*GorySoft_014 JsonResult*/ FeedbackForm(FeedbackViewModel model)
        {
            // Vadim_Dyl_39309162: проверка полей, ИНН/организации для КП и ремонта
            var fieldError = ValidateFeedbackModel(model);
            if (fieldError != null)
                return Json(new LoginResult("error", fieldError));

            var fileError = ValidateFeedbackFiles(model.Files);
            if (fileError != null)
                return Json(new LoginResult("error", fileError));

            if (!string.IsNullOrEmpty(model.Secret))
            {
                return Json(new LoginResult("error", T("Feedback.Index.WrongData")));
            }

            // Vadim_Dyl_39309162: на форме обратной связи вместо BotDetect работает невидимая
            // Яндекс SmartCaptcha (проверка — в ModulesExecuter.CheckInfo(ECheckType.Feedback) ниже).

            //if (SettingsCheckout.IsShowUserAgreementText && !model.Agree)GorySoft_033
            //{
            //    return Json(new LoginResult("error", T("User.Registration.ErrorAgreement")));
            //}

            model.Name = StringHelper.HtmlEncode(model.Name);
            model.Email = StringHelper.HtmlEncode(model.Email);
            model.Phone = StringHelper.HtmlEncode(model.Phone);
            model.Message = StringHelper.HtmlEncode(model.Message);
            model.OrderNumber = StringHelper.HtmlEncode(model.OrderNumber);
            model.INN = StringHelper.HtmlEncode(model.INN);
            model.CompanyName = StringHelper.HtmlEncode(model.CompanyName);
            model.CompanyAddress = StringHelper.HtmlEncode(model.CompanyAddress);
            model.CompanyKPP = StringHelper.HtmlEncode(model.CompanyKPP);
            model.Items = StringHelper.HtmlEncode(model.Items);

            var allowMessage = ModulesExecuter.CheckInfo(System.Web.HttpContext.Current, Core.Modules.Interfaces.ECheckType.Feedback, model.Email, model.Name, message: model.Message);
            if (!allowMessage)
            {
                return Json(new LoginResult("error", T("Common.SpamCheckFailed")));
            }

            var crmEnabled = !SaasDataService.IsSaasEnabled ||
                             (SaasDataService.IsSaasEnabled && SaasDataService.CurrentSaasData.HaveCrm);
            if (SettingsFeedback.FeedbackAction == EnFeedbackAction.SendEmail
                || (SettingsFeedback.FeedbackAction == EnFeedbackAction.CreateLead && !crmEnabled))
            {
                // Vadim_Dyl_39309162: вложения уходят в Pyrus через request.AddAttachments, текст сообщения не меняем
                KeyValuePair<PyrusApiClient.TaskWithComments, string> pyrusResponse;
                if (model.MessageType == FeedbackType.Thanks)
                {
                    //pyrusResponse = await PyrusApiService.CreateFormTaskFeedbackSales(1535344, model);
                    pyrusResponse = await PyrusApiService.CreateFormTaskFeedbackThanks(2329434, model);
                }
                else if (model.MessageType == FeedbackType.Question || model.MessageType == FeedbackType.Offer ||
                         model.MessageType == FeedbackType.Abuse)
                {
                    if (model.OrderNumber.IsNotEmpty())
                    {
                        var order = OrderService.GetOrderByNumber(model.OrderNumber);
                        if (order != null)
                            model.OrderDate = order.OrderDate;
                    }
                    pyrusResponse = await PyrusApiService.CreateFormTaskFeedbackSales(1535344, model);
                }
                else if (model.MessageType == FeedbackType.KP)
                {
                    pyrusResponse = await PyrusApiService.CreateFormTaskFeedbackSales(1535344/*1493585*/, model);
                }
                else
                    pyrusResponse = await PyrusApiService.CreateFormTaskFeedback(1514828, model);
                if (pyrusResponse.Key == null)
                    return Json(new LoginResult("error", pyrusResponse.Value));
                else
                    return Json(new LoginResult("succes", null, "feedback/success?task=" + pyrusResponse.Key.Id.ToString()));
            }
            else if (SettingsFeedback.FeedbackAction == EnFeedbackAction.CreateLead && crmEnabled)
            {
                CreateLead(model);
            }

            return Json(new LoginResult("succes"));
        }

        private void CreateLead(FeedbackViewModel model)
        {
            var message =
                string.Format("{0} со страницы \"{1}\"{2}: \n{3}",
                model.MessageType.Localize(),
                T("Feedback.Index.FeedbackHeader"),
                !string.IsNullOrWhiteSpace(model.OrderNumber) ? " к заказу " + model.OrderNumber : "",
                model.Message.Replace("\n", "<br>"));

            var source = OrderSourceService.GetOrderSource(OrderType.Feedback);

            var lead = new Lead()
            {
                Email = model.Email,
                FirstName = model.Name,
                Phone = model.Phone,
                CustomerId = CustomerContext.CurrentCustomer.RegistredUser ? CustomerContext.CustomerId : default,

                Customer = new Customer(CustomerGroupService.DefaultCustomerGroup)
                {
                    FirstName = model.Name,
                    EMail = model.Email,
                    Phone = model.Phone,
                    StandardPhone = model.Phone != null ? StringHelper.ConvertToStandardPhone(model.Phone) : default,
                    CustomerRole = Role.User
                },

                Comment = message,
                OrderSourceId = source?.Id ?? 0,
                
                Country = IpZoneContext.CurrentZone.CountryName,
                Region = IpZoneContext.CurrentZone.Region,
                District = IpZoneContext.CurrentZone.District,
                City = IpZoneContext.CurrentZone.City,
                Zip = IpZoneContext.CurrentZone.Zip
            };

            LeadService.AddLead(lead);

            Track.TrackService.TrackEvent(Track.ETrackEvent.Core_Leads_LeadCreated_Desktop);
        }

        public ActionResult Success(int task)//GlorySoft_014
        {
            // Vadim_Dyl_39309162: номер заявки и телефон для блока успешной отправки
            var phone = SettingsMain.Phone;
            var model = new FeedbackSuccessModel
            {
                TaskId = task,
                Phone = phone,
                PhoneHref = GetPhoneHref(phone),
                ThankYouPage = new ThankYouPageHandler(null, null).Execute()
            };

            SetMetaInformation(T("Feedback.Success.Success"));

            return View(model);
        }

        // Vadim_Dyl_39309162: валидация полей формы обратной связи
        private string ValidateFeedbackModel(FeedbackViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Message))
                return "Опишите обращение в поле «Ваше сообщение».";
            if (string.IsNullOrWhiteSpace(model.Name))
                return "Укажите ваше имя.";
            if (string.IsNullOrWhiteSpace(model.Email) || !ValidationHelper.IsValidEmail(model.Email))
                return "Адрес должен быть в формате name@company.ru.";
            if (string.IsNullOrWhiteSpace(model.Phone))
                return "Введите номер полностью: 11 цифр с кодом страны.";

            if (model.MessageType == FeedbackType.KP)
            {
                if (!IsValidInn(model.INN))
                    return "ИНН — нужно 10 или 12 цифр.";
                if (string.IsNullOrWhiteSpace(model.CompanyName))
                    return "Название организации нужно, чтобы подготовить КП.";
            }

            if (model.MessageType == FeedbackType.Thanks)
            {
                if (model.ThanksType == 0 && !model.OrderDate.HasValue)
                    return "Укажите дату покупки.";
                if (model.CustomerType == (int)CustomerType.LegalEntity && !IsValidInn(model.INN))
                    return "Укажите 10 цифр для юрлица или 12 — для ИП.";
            }

            return null;
        }

        private static bool IsValidInn(string inn)
        {
            var value = (inn ?? string.Empty).Trim();
            return (value.Length == 10 || value.Length == 12) && value.All(char.IsDigit);
        }

        private static string ValidateFeedbackFiles(IEnumerable<HttpPostedFileBase> files)
        {
            if (files == null)
                return null;

            foreach (var file in files)
            {
                if (file == null || file.ContentLength <= 0 || string.IsNullOrWhiteSpace(file.FileName))
                    continue;

                if (file.ContentLength > MaxFeedbackFileSize)
                    return "Файл «" + file.FileName + "» больше 10 МБ.";

                var extension = (Path.GetExtension(file.FileName) ?? string.Empty).ToLowerInvariant();
                if (!AllowedFeedbackExtensions.Contains(extension))
                    return "Файл «" + file.FileName + "»: этот тип файла не подходит.";
            }

            return null;
        }

        private static string GetPhoneHref(string phone)
        {
            var digits = new string((phone ?? string.Empty).Where(c => char.IsDigit(c) || c == '+').ToArray());
            if (digits.Length == 11 && digits[0] == '8')
                return "+7" + digits.Substring(1);
            if (digits.Length == 11 && digits[0] == '7')
                return "+" + digits;
            return digits;
        }

        [HttpPost]
        public JsonResult FillItemsFromBasket()//GlorySoft_014
        {
            var result = "";

            try
            {
                var shpCart = ShoppingCartService.CurrentShoppingCart;
                var list = new List<string>();
                foreach (var item in shpCart)
                    list.Add(string.Format("{0} - {1}", item.ArtNo, item.Amount));
                result = list.AggregateString('\n');
            }
            catch (Exception e)
            {
                return JsonError(e.Message);
            }

            return JsonOk(result);
        }

    }
}