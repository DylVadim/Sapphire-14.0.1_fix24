using System;
using System.Linq;
using AdvantShop.Statistic;
using AdvantShop.Customers;
using AdvantShop.Module.DaData.Services;

namespace AdvantShop.Module.DaData.Handlers.Settings
{
    public class SetCustomersGenderHandler
    {
        public void Execute()
        {
            if (CommonStatistic.IsRun)
            {
                return;
            }

            CommonStatistic.StartNew(() =>
                {
                    var customers = CustomerService.GetCustomers().Where(x => !x.IsAdmin && !x.IsModerator).ToList();
                    CommonStatistic.TotalRow = customers.Count;
                    foreach (var customer in customers)
                    {
                        if (!CommonStatistic.IsRun || CommonStatistic.IsBreaking)
                            return;

                        try
                        {
                            if (DaDataService.SetCustomerGender(customer, false))
                                CommonStatistic.TotalUpdateRow++;
                        }
                        catch (Exception ex)
                        {
                            CommonStatistic.TotalErrorRow++;
                            CommonStatistic.WriteLog(ex.Message);
                        }

                        CommonStatistic.RowPosition++;
                    }
                },
                "modules/details/" + DaData.ModuleId,
                "Обработка доп. полей покупателей");
        }
    }
}
