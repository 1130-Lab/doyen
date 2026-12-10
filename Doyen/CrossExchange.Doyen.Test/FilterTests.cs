using System.Collections.ObjectModel;
using CrossExchange.Doyen.Models;
using CrossExchange.Models.Enums;
using SequelFilter;

namespace CrossExchange.Doyen.Test
{
    [TestClass]
    public sealed class FilterTests
    {
        [TestMethod]
        public void FilterSetup()
        {
            DoyenBalance binanceUSbalance1 = new DoyenBalance()
            {
                Exchange = CEExchangeType.BinanceUS.ToString(),
                Account = "BinanceUS",
                Symbol = "BTC",
                Available = 1.0m,
                Locked = 0.0m
            };
            DoyenBalance krakenBalance2 = new DoyenBalance()
            {
                Exchange = CEExchangeType.Kraken.ToString(),
                Account = "Kraken",
                Symbol = "ETH",
                Available = 1.0m,
                Locked = 0.0m
            };
            ObservableCollection<DoyenBalance> balances = new ObservableCollection<DoyenBalance>()
            {
                binanceUSbalance1, krakenBalance2
            };

            FilterPropertyCollection<DoyenBalance> filterProperties1 = new FilterPropertyCollection<DoyenBalance>(binanceUSbalance1);
            Assert.IsNotNull(filterProperties1);

            FilterPropertyCollection<DoyenBalance> filterProperties2 = new FilterPropertyCollection<DoyenBalance>(krakenBalance2);
            Assert.IsNotNull(filterProperties2);

            var filter1 = new GridFilterItem()
            {
                Property1 = new FilterProperty() 
                { 
                    Property = "Account", 
                    PropertyType = typeof(string)
                },
                Property2 = new FilterProperty()
                {
                    Property = "BinanceUS",
                    PropertyType = typeof(string)
                },
                Comparator = FilterComparator.Equal
            };

            var filter2 = new GridFilterItem()
            {
                Property1 = new FilterProperty()
                {
                    Property = filterProperties1.PropertyMap.Skip(1).First().Key.Name,
                    PropertyType = typeof(string)
                },
                Property2 = new FilterProperty()
                {
                    Property = CEExchangeType.Kraken.ToString(),
                    PropertyType = typeof(string)
                },
                Comparator = FilterComparator.Equal
            };

            Assert.IsTrue(filter1.Valid());
            Assert.IsTrue(filter2.Valid());

            string filterString = filter1.ToString();
            var matches = balances.Where(filterString).ToList();
            Assert.IsNotNull(matches);
            Assert.AreEqual(1, matches.Count);

            string filterString2 = filter2.ToString();
            var matches2 = balances.Where(filterString2).ToList();
            Assert.IsNotNull(matches2);
            Assert.AreEqual(1, matches2.Count);


            GridFilterItemGroup group1 = new GridFilterItemGroup()
            {
                Group = new List<GridFilterItem>() { filter1 },
                OuterOperator = FilterOperator.Or
            };

            GridFilterItemGroup group2 = new GridFilterItemGroup()
            {
                Group = new List<GridFilterItem>() { filter2 },
                OuterOperator = FilterOperator.None
            };

            GridFilter filter = new GridFilter()
            {
                Groups = new List<GridFilterItemGroup>() { group1, group2 },
            };

            string groupString = filter.ToString();
            var matches3 = balances.Where(groupString).ToList();
            Assert.IsNotNull(matches3);
            Assert.AreEqual(2, matches3.Count);
        }

        [TestMethod]
        public void TestMethod1()
        {
            DoyenBalance binanceUSbalance1 = new DoyenBalance()
            {
                Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS.ToString(),
                Account = "BinanceUS",
                Symbol = "BTC",
                Available = 1.0m,
                Locked = 0.0m
            };
            DoyenBalance binanceUSbalance2 = new DoyenBalance()
            {
                Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS.ToString(),
                Account = "BinanceUS",
                Symbol = "ETH",
                Available = 1.0m,
                Locked = 0.0m
            };
            DoyenBalance binanceUSbalance3 = new DoyenBalance()
            {
                Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS.ToString(),
                Account = "BinanceUS",
                Symbol = "USDC",
                Available = 1.0m,
                Locked = 0.0m
            };
            DoyenBalance krakenBalance1 = new DoyenBalance()
            {
                Exchange = CrossExchange.Models.Enums.CEExchangeType.Kraken.ToString(),
                Account = "Kraken",
                Symbol = "BTC",
                Available = 1.0m,
                Locked = 0.0m
            };
            DoyenBalance krakenBalance2 = new DoyenBalance()
            {
                Exchange = CrossExchange.Models.Enums.CEExchangeType.Kraken.ToString(),
                Account = "Kraken",
                Symbol = "ETH",
                Available = 1.0m,
                Locked = 0.0m
            };
            DoyenBalance krakenBalance3 = new DoyenBalance()
            {
                Exchange = CrossExchange.Models.Enums.CEExchangeType.Kraken.ToString(),
                Account = "Kraken",
                Symbol = "USDC",
                Available = 1.0m,
                Locked = 0.0m
            };
            ObservableCollection<DoyenBalance> balances = new ObservableCollection<DoyenBalance>()
            {
                binanceUSbalance1, binanceUSbalance2, binanceUSbalance3,
                krakenBalance1, krakenBalance2, krakenBalance3
            };
            Dictionary<string, DoyenBalance> data = new Dictionary<string, DoyenBalance>();
            foreach(var balance in balances)
            {
                data.Add(GetPositionKey(balance), balance);
            }
            var filter = SequelFilterParser.Parse("Symbol = 'USDC'");
            var matches = data.Where(d => d.Value != null && filter.Matches(d.Value)).ToList();
            Assert.IsNotNull(matches);
        }

        private string GetPositionKey(DoyenBalance balance)
        {
            return $"{balance.Exchange}-{balance.Symbol}";
        }
    }
}
