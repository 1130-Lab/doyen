# Interactive Brokers (IBKR) integration

The IBKR adapter talks to TWS or IB Gateway through IB's TWS API (`IBApi` namespace).
That API is licensed by Interactive Brokers under the IB API Non-Commercial / Commercial
License and is **not** included in this repository. Each developer downloads it from IB.

Without it, the solution still builds. The IBKR files are left out of the build:

| Project | Files excluded without the API |
|---|---|
| `CrossExchange.Stocks` | `Exchange/IBKRClient.cs`, `Websockets/IBKR*.cs` |
| `CrossExchange.Test` | `IBKRTest.cs`, `CrossClient.cs` |
| `SimpleSpreadTrader` | all code (builds as an empty library) |

## Building with IBKR

1. Download the TWS API (10.x, a release with protobuf support) from
   https://interactivebrokers.github.io/ and unpack it.
2. Point the build at its C# client project:

   ```sh
   export IbkrApiProject=/path/to/IBJts/source/CSharpClient/client/CSharpAPI.csproj
   dotnet build Drasil.sln
   # or: dotnet build Drasil.sln -p:IbkrApiProject=/path/to/CSharpAPI.csproj
   ```

3. Run TWS or IB Gateway with the API enabled. `IBKRClient` defaults to
   `localhost:7496` (TWS live), client id `1`.

## Data shapes

IB pushes everything through `EWrapper` callbacks. `IBKRClient` implements `EWrapper`,
maps each callback to the CrossExchange models, and forwards it to
`IBKRPublicWebSocket` (market data) or `IBKRAuthenticatedWebSocket` (account/orders).
Requests are keyed by an integer `tickerId`/`reqId`; the client keeps a
`reqId -> symbol` map to resolve them.

### Instruments

`Contract { Symbol, SecType = "STK", Exchange = "SMART", Currency = "USD" }`,
built by `IBKRClient.CreateStockContract`.

### Market data (`IBKRPublicWebSocket`)

| IB callback | Fields | Maps to |
|---|---|---|
| `tickPrice(tickerId, field, price, attribs)` | `field`: 1 bid, 2 ask, 4 last, 6 high, 7 low, 9 close | `CEQuote.Bid/Ask/Last` |
| `tickSize(tickerId, field, size)` | `field`: 0 bid size, 3 ask size, 5 last size, 8 volume | logged only, not mapped |
| `tickByTickBidAsk(reqId, time, bidPrice, askPrice, bidSize, askSize, attrib)` | `time` = Unix seconds | `CEQuote` |
| `tickByTickAllLast(reqId, tickType, time, price, size, attrib, exchange, specialConditions)` | one print per call | `CETrade` |
| `updateMktDepth(tickerId, position, operation, side, price, size)` | `operation`: 0 insert, 1 update, 2 delete; `side`: 0 ask, 1 bid | `CEBook.AddOrUpdateBid/Ask` (delete = size 0) |
| `historicalData(reqId, Bar)` / `historicalDataUpdate` | `Bar { Time (string), Open, High, Low, Close, Volume, WAP, Count }` | `CECandlestick` (`QuoteVolume = Volume * WAP`) |
| `realtimeBar(reqId, date, open, high, low, close, volume, WAP, count)` | 5-second bars, `date` = Unix seconds | `CECandlestick` |

Prices arrive as `double`, sizes as `decimal`; the adapter casts prices to `decimal`.

### Orders and account (`IBKRAuthenticatedWebSocket`)

| IB callback | Fields | Maps to |
|---|---|---|
| `nextValidId(orderId)` | first usable order id after connect | order id counter |
| `managedAccounts(accountsList)` | comma-separated account ids | account selection |
| `openOrder(orderId, Contract, Order, OrderState)` | `Order { Action "BUY"/"SELL", TotalQuantity, LmtPrice, OrderType }` | `CEOrder` |
| `orderStatus(orderId, status, filled, remaining, avgFillPrice, permId, parentId, lastFillPrice, clientId, whyHeld, mktCapPrice)` | `status` string, see below | `CEOrder.SizeFilled/FillPrice/Status` |
| `execDetails(reqId, Contract, Execution)` | `Execution { ExecId, Shares, Price, Side, Time }` | `CETrade` (own fill) |
| `completedOrder(Contract, Order, OrderState)` | finished orders | `CEOrder` |
| `updatePortfolio(Contract, position, marketPrice, marketValue, averageCost, unrealizedPNL, realizedPNL, accountName)` | per position | logged only, not mapped |
| `position(account, Contract, pos, avgCost)` | per position | logged only, not mapped |
| `updateAccountValue(key, value, currency, accountName)` | key/value pairs, e.g. `NetLiquidation`, `CashBalance` | `CEAccountBalance.Balances[currency].Available`, from `CashBalance`/`TotalCashValue` only |

Order status mapping (`IBKRClient.MapOrderStatus`):

| IB `status` | `CEOrderStatus` |
|---|---|
| `PendingSubmit`, `PreSubmitted` | `Opening` |
| `Submitted` | `Open` |
| `PendingCancel` | `Cancelling` |
| `Cancelled` | `Cancelled` |
| `Filled` | `Filled` |
| `Inactive`, anything else | `Unknown` |

### Errors

`error(id, time, code, message, advancedOrderRejectJson)`: `id` is the request or order id
(`-1` for connection-level notices). Codes 2104/2106/2158 are informational "data farm OK"
messages, not failures.
