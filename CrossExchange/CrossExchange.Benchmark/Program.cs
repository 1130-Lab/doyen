using System.Text.Json;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using CrossExchange.Crypto.Json;
using CrossExchange.Models;
using CrossExchange.Websockets;

namespace CrossExchange.Benchmark
{
    [MemoryDiagnoser] // measures allocations
    [SimpleJob(BenchmarkDotNet.Jobs.RuntimeMoniker.Net10_0)] // adapt to .NET 10 if available in your environment
    public class MyClassBench
    {
        Dictionary<string, string> strings = new Dictionary<string, string>();

        [GlobalSetup]
        public void Setup()
        {
            strings = new Dictionary<string, string>()
            {
                { "key1", "value1" },
                { "key2", "value2" },
                { "key3", "value3" },
                { "key4", "value1" },
                { "key5", "value2" },
                { "key6", "value3" },
                { "key7", "value1" },
                { "key8", "value2" },
                { "key9", "value3" },
                { "ABCD", "EFGH" },
            };
        }

        [Benchmark]
        public void ParseLookup()
        {
            string jsonString =
                @"{
  ""type"": ""l2_updates"",
  ""symbol"": ""BTCUSD"",
  ""changes"": [[""sell"", ""9160.20"", ""0.1921229751""]]
}";
            var message = JsonDocument.Parse(jsonString);
            var rootElement = message.RootElement;
            if (rootElement.TryGetProperty("symbol", out JsonElement typeElement))
            {
                var typeValue = typeElement.GetString();
            }
        }

        [Benchmark]
        public void PeekLookup()
        {
            string testString =
                @"{
  ""type"": ""l2_updates"",
  ""symbol"": ""BTCUSD"",
  ""changes"": [[""sell"", ""9160.20"", ""0.1921229751""]]
}";
            string searchFor = "symbol";
            int foundIndex = -1;
            int startValueIndex = -1;
            int endValueIndex = -1;
            string value = string.Empty;
            for (int i = 1; i < testString.Length; i++)
            {
                if (foundIndex == -1)
                {
                    if (testString[i] == searchFor[0])
                    {
                        if (testString.Substring(i, searchFor.Length) == searchFor)
                        {
                            foundIndex = i;
                            i += searchFor.Length;
                        }
                    }
                }
                else if (startValueIndex == -1)
                {
                    if (testString[i] == '"')
                    {
                        startValueIndex = i + 1;
                    }
                }
                else if (endValueIndex == -1)
                {
                    if (testString[i] == '"')
                    {
                        endValueIndex = i;
                        value = testString.Substring(
                            startValueIndex,
                            endValueIndex - startValueIndex
                        );
                        break;
                    }
                }
            }
        }

        [Benchmark]
        public void PeekLookup2()
        {
            string testString =
                @"{
  ""type"": ""l2_updates"",
  ""symbol"": ""BTCUSD"",
  ""changes"": [[""sell"", ""9160.20"", ""0.1921229751""]]
}";
            ReadOnlySpan<char> span = testString.AsSpan();

            // look for the property name including quotes to avoid extra checks
            ReadOnlySpan<char> quotedKey = "\"symbol\"".AsSpan();
            int keyPos = span.IndexOf(quotedKey);
            if (keyPos < 0)
                return;

            // slice after the key to find the ':' and the value
            ReadOnlySpan<char> afterKey = span.Slice(keyPos + quotedKey.Length);

            // find the colon (:) that separates name and value
            int colonPos = afterKey.IndexOf(':');
            if (colonPos < 0)
                return;

            // slice after the colon and trim leading whitespace
            ReadOnlySpan<char> afterColon = afterKey.Slice(colonPos + 1).TrimStart();

            // If the value is a JSON string, it will start with a quote
            if (!afterColon.IsEmpty && afterColon[0] == '"')
            {
                // find closing quote
                ReadOnlySpan<char> valueArea = afterColon.Slice(1); // skip opening quote
                int endQuote = valueArea.IndexOf('"');
                if (endQuote < 0)
                    return;

                ReadOnlySpan<char> valueSpan = valueArea.Slice(0, endQuote);
                // allocate only once for the extracted value string
                string value = valueSpan.ToString();
            }
            else
            {
                // value is non-string (number, boolean, null) — find end by comma or brace
                int end = valueEndIndex(afterColon);
                ReadOnlySpan<char> valueSpan = afterColon.Slice(0, end).Trim();
                string value = valueSpan.ToString();
            }

            static int valueEndIndex(ReadOnlySpan<char> s)
            {
                // find first comma or closing brace (or end of span)
                int comma = s.IndexOf(',');
                int brace = s.IndexOf('}');
                if (comma < 0 && brace < 0)
                    return s.Length;
                if (comma < 0)
                    return brace;
                if (brace < 0)
                    return comma;
                return Math.Min(comma, brace);
            }
        }
        /*
        [Benchmark]
        public void StringPeek()
        {
            string testString = "ABCDEFGHT";
            string symbol = testString.Substring(0, testString.Length - 2);
            char channel = testString[testString.Length - 1];
        }

        [Benchmark]
        public void StringPeek2()
        {
            string testString = "ABCDEFGHT";
            char[] chars = new char[testString.Length - 1];
            Array.Copy(testString.ToCharArray(), 0, chars, 0, testString.Length - 1);
            char channel = testString[testString.Length - 1];
        }
        */
        /*
        [Benchmark]
        public void TruncateBookInplace()
        {
            var book = new CEBook(CrossExchange.Models.Enums.CEExchangeType.BinanceUS)
            {
                Asks = new List<CEBookLevel>()
                {
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 100001m,
                        Size = 1.5m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Ask,
                    },
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 100002m,
                        Size = 2.5m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Ask,
                    },
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 100003m,
                        Size = 3.5m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Ask,
                    },
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 100004m,
                        Size = 4.5m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Ask,
                    },
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 100005m,
                        Size = 5.5m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Ask,
                    },
                },
                Bids = new List<CEBookLevel>()
                {
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 100000m,
                        Size = 1.0m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Bid,
                    },
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 99999m,
                        Size = 2.0m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Bid,
                    },
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 99998m,
                        Size = 3.0m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Bid,
                    },
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 99997m,
                        Size = 4.0m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Bid,
                    },
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 99996m,
                        Size = 5.0m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Bid,
                    },
                },
            };
            for (int i = 0; i < 100; i++)
            {
                book.AddOrUpdateAsk(
                    CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                    "BTCUSDT",
                    book.Asks[0].Price - 0.001m * i,
                    book.Asks[0].Size + 0.001m * i
                );
                book.AddOrUpdateBid(
                    CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                    "BTCUSDT",
                    book.Bids[0].Price + 0.001m * i,
                    book.Bids[0].Size + 0.001m * i
                );
            }
        }

        [Benchmark]
        public void TruncateBookOld()
        {
            var book = new CEBook(CrossExchange.Models.Enums.CEExchangeType.BinanceUS)
            {
                Asks = new List<CEBookLevel>()
                {
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 100001m,
                        Size = 1.5m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Ask,
                    },
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 100002m,
                        Size = 2.5m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Ask,
                    },
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 100003m,
                        Size = 3.5m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Ask,
                    },
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 100004m,
                        Size = 4.5m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Ask,
                    },
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 100005m,
                        Size = 5.5m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Ask,
                    },
                },
                Bids = new List<CEBookLevel>()
                {
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 100000m,
                        Size = 1.0m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Bid,
                    },
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 99999m,
                        Size = 2.0m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Bid,
                    },
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 99998m,
                        Size = 3.0m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Bid,
                    },
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 99997m,
                        Size = 4.0m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Bid,
                    },
                    new CEBookLevel()
                    {
                        Exchange = CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                        Symbol = "BTCUSDT",
                        Price = 99996m,
                        Size = 5.0m,
                        Side = CrossExchange.Models.Enums.CEBookLevelSide.Bid,
                    },
                },
            };
            for (int i = 0; i < 100; i++)
            {
                book.AddOrUpdateAsk(
                    CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                    "BTCUSDT",
                    book.Asks[0].Price - 0.001m * i,
                    book.Asks[0].Size + 0.001m * i
                );
                book.AddOrUpdateBid(
                    CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                    "BTCUSDT",
                    book.Bids[0].Price + 0.001m * i,
                    book.Bids[0].Size + 0.001m * i
                );
                book.TruncateBook();
            }
        }
        */
        /*
        [Benchmark]
        public void JsonParseAndFetch()
        {
            BinanceOrderBookUpdate msg = new BinanceOrderBookUpdate()
            {
                FirstUpdateId = 1,
                LastUpdateId = 2,
                Bids = new List<List<string>>()
                {
                    new List<string>() { "100000", "1.0" },
                    new List<string>() { "99999", "2.0" },
                    new List<string>() { "99998", "3.0" },
                    new List<string>() { "99997", "4.0" },
                    new List<string>() { "99996", "5.0" },
                },
                Asks = new List<List<string>>()
                {
                    new List<string>() { "100001", "1.5" },
                    new List<string>() { "100002", "2.5" },
                    new List<string>() { "100003", "3.5" },
                    new List<string>() { "100004", "4.5" },
                    new List<string>() { "100005", "5.5" },
                },
            };
            string json = JsonSerializer.Serialize(msg);
            for (int i = 0; i < 100; i++)
            {
                var message = JsonDocument.Parse(json);
                var rootElement = message.RootElement;
                long firstUpdateId = rootElement.GetProperty("U").GetInt64();
                long lastUpdateId = rootElement.GetProperty("u").GetInt64();
                var bids = rootElement.GetProperty("b").EnumerateArray();
                var asks = rootElement.GetProperty("a").EnumerateArray();
                foreach (var bid in bids)
                {
                    decimal price = decimal.Parse(bid[0].GetString()!);
                    decimal size = decimal.Parse(bid[1].GetString()!);
                }
                foreach (var ask in asks)
                {
                    decimal price = decimal.Parse(ask[0].GetString()!);
                    decimal size = decimal.Parse(ask[1].GetString()!);
                }
            }
        }

        [Benchmark]
        public void JsonParseOnly()
        {
            BinanceOrderBookUpdate msg = new BinanceOrderBookUpdate()
            {
                FirstUpdateId = 1,
                LastUpdateId = 2,
                Bids = new List<List<string>>()
                {
                    new List<string>() { "100000", "1.0" },
                    new List<string>() { "99999", "2.0" },
                    new List<string>() { "99998", "3.0" },
                    new List<string>() { "99997", "4.0" },
                    new List<string>() { "99996", "5.0" },
                },
                Asks = new List<List<string>>()
                {
                    new List<string>() { "100001", "1.5" },
                    new List<string>() { "100002", "2.5" },
                    new List<string>() { "100003", "3.5" },
                    new List<string>() { "100004", "4.5" },
                    new List<string>() { "100005", "5.5" },
                },
            };
            string json = JsonSerializer.Serialize(msg);
            for (int i = 0; i < 100; i++)
            {
                var message = JsonSerializer.Deserialize<BinanceOrderBookUpdate>(json);
                var uidF = message.FirstUpdateId;
                var uidL = message.LastUpdateId;
                foreach (var ask in message.Asks)
                {
                    var askRef = ask;
                }
                foreach (var bid in message.Bids)
                {
                    var bidRef = bid;
                }
            }
        }
        */

        /*
        [Benchmark]
        public void UpdateBookNew()
        {
            BinanceOrderBookUpdate msg = new BinanceOrderBookUpdate()
            {
                FirstUpdateId = 1,
                LastUpdateId = 2,
                Bids = new List<List<string>>()
                {
                    new List<string>() { "100000", "1.0" },
                    new List<string>() { "99999", "2.0" },
                    new List<string>() { "99998", "3.0" },
                    new List<string>() { "99997", "4.0" },
                    new List<string>() { "99996", "5.0" },
                },
                Asks = new List<List<string>>()
                {
                    new List<string>() { "100001", "1.5" },
                    new List<string>() { "100002", "2.5" },
                    new List<string>() { "100003", "3.5" },
                    new List<string>() { "100004", "4.5" },
                    new List<string>() { "100005", "5.5" },
                },
            };

            var book = new CEBook(CrossExchange.Models.Enums.CEExchangeType.BinanceUS);
            for (int i = 0; i < 100; i++)
            {
                msg.Asks[0][0] = i.ToString();
                msg.Bids[0][0] = i.ToString();
                string json = JsonSerializer.Serialize(msg);
                msg.UpdateBook(book, json);
            }
        }

        [Benchmark]
        public void UpdateBookClassic()
        {
            BinanceOrderBookUpdate msg = new BinanceOrderBookUpdate()
            {
                FirstUpdateId = 1,
                LastUpdateId = 2,
                Bids = new List<List<string>>()
                {
                    new List<string>() { "100000", "1.0" },
                    new List<string>() { "99999", "2.0" },
                    new List<string>() { "99998", "3.0" },
                    new List<string>() { "99997", "4.0" },
                    new List<string>() { "99996", "5.0" },
                },
                Asks = new List<List<string>>()
                {
                    new List<string>() { "100001", "1.5" },
                    new List<string>() { "100002", "2.5" },
                    new List<string>() { "100003", "3.5" },
                    new List<string>() { "100004", "4.5" },
                    new List<string>() { "100005", "5.5" },
                },
            };
            CEWebSocketPublic pubsocket = new CEWebSocketPublic(new CEExchange() { }, "test");

            for (int i = 0; i < 100; i++)
            {
                msg.Asks[0][0] = i.ToString();
                msg.Bids[0][0] = i.ToString();
                string json = JsonSerializer.Serialize(msg);
                msg.UpdateBookClassic(pubsocket, "BTCUSDT", json);
            }
        }
*/
        // Check find and replace iteration in replacing book levels
        // versus generating a hashcode and checking for existence
        /*
        [Benchmark]
        public void FindAndReplace()
        {
            CEBook book = new CEBook(CrossExchange.Models.Enums.CEExchangeType.BinanceUS);
            for (int i = 0; i < 20; i++)
            {
                book.AddOrUpdateAskIterative(
                    CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                    "BTCUSD",
                    100_000 + i,
                    1.0m + i
                );
            }
        }

        [Benchmark]
        public void HashCodeCheck()
        {
            CEBook book = new CEBook(CrossExchange.Models.Enums.CEExchangeType.BinanceUS);
            for (int i = 0; i < 20; i++)
            {
                book.AddOrUpdateAsk(
                    CrossExchange.Models.Enums.CEExchangeType.BinanceUS,
                    "BTCUSD",
                    100_000 + i,
                    1.0m + i
                );
            }
        }
        */
    }

    internal class Program
    {
        static void Main(string[] args)
        {
            var summary = BenchmarkRunner.Run<MyClassBench>();
            Console.WriteLine(summary);
        }
    }
}
