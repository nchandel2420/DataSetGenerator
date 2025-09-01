using System;
using System.Globalization;
using System.IO;
using System.Text;

internal static class Program
{
    static int Main(string[] args)
    {
        // Defaults
        long orders = 1_000_000;
        long trades = 1_000_000;
        string outDir = "./data";

        // Parse args
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--orders" && i + 1 < args.Length && long.TryParse(args[i + 1], out var o)) orders = o;
            if (args[i] == "--trades" && i + 1 < args.Length && long.TryParse(args[i + 1], out var t)) trades = t;
            if (args[i] == "--out" && i + 1 < args.Length) outDir = args[i + 1];
        }

        Directory.CreateDirectory(outDir);

        Console.WriteLine($"Generating:");
        Console.WriteLine($"  Orders : {orders:n0}");
        Console.WriteLine($"  Trades : {trades:n0}");
        Console.WriteLine($"  Output : {Path.GetFullPath(outDir)}");

        var orderPath = Path.Combine(outDir, "OrderBook.csv");
        var tradePath = Path.Combine(outDir, "TradeBook.csv");

        GenerateOrders(orderPath, orders);
        GenerateTrades(tradePath, trades);

        Console.WriteLine("Done.");
        return 0;
    }

    // ---------- ORDER BOOK (50 COLUMNS) ----------
    private static readonly string[] OrderHeader = new[]
    {
        "OrderId","Symbol","Side","Price","Quantity","OrderType","Exchange","BrokerId","ClientId","Status",
        "CreatedTime","UpdatedTime","TradeCount","AvgTradePrice","CancelledQty","FilledQty","RemainingQty","MarketSegment","OrderCategory","AlgoFlag",
        "ParentOrderId","ChildOrderCount","RiskLimitUsed","RiskLimitRemaining","TraderId","DeskId","ExchangeOrderId","ExternalRef","SourceSystem","Priority",
        "TIF","ExpiryDate","LastUpdateBy","GatewayId","VenueCode","Country","Currency","PriceBandLow","PriceBandHigh","CircuitBreakerHit",
        "AuctionFlag","IcebergTotalQty","IcebergDisclosedQty","IcebergRemaining","OCOGroupId","StopPrice","TriggeredFlag","LastMatchedTime","CustomField1","CustomField2"
    };

    private static void GenerateOrders(string path, long rows)
    {
        var rnd = Random.Shared;
        string[] symbols = { "INFY", "TCS", "RELIANCE", "HDFCBANK", "ICICIBANK", "SBIN", "ITC", "LT", "HCLTECH", "WIPRO" };
        string[] sides = { "BUY", "SELL" };
        string[] status = { "OPEN", "PARTIALLY_FILLED", "FILLED", "CANCELLED" };
        string[] orderTypes = { "LIMIT", "MARKET", "SL", "SL-M" };
        string[] tif = { "DAY", "GFD", "GTD", "IOC", "FOK" };
        string[] venues = { "NSE", "BSE" };

        using var fs = File.Open(path, FileMode.Create, FileAccess.Write, FileShare.Read);
        using var sw = new StreamWriter(fs, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        sw.WriteLine(string.Join(",", OrderHeader));

        var sb = new StringBuilder(512);
        var start = DateTime.UtcNow;

        for (long i = 1; i <= rows; i++)
        {
            var created = start.AddMilliseconds(i);
            var updated = created.AddMilliseconds(rnd.Next(0, 5000));
            var qty = rnd.Next(1, 100_000);
            var filled = rnd.Next(0, qty);
            var remaining = qty - filled;
            var price = 1000 + rnd.NextDouble() * 4000;
            var pbLow = price * 0.9;
            var pbHigh = price * 1.1;

            sb.Clear();
            AppendCsv(sb,
                i,                                      // OrderId
                symbols[rnd.Next(symbols.Length)],      // Symbol
                sides[rnd.Next(2)],                     // Side
                price.ToString("F2", CultureInfo.InvariantCulture), // Price
                qty,                                    // Quantity
                orderTypes[rnd.Next(orderTypes.Length)],// OrderType
                venues[rnd.Next(venues.Length)],        // Exchange
                $"B{rnd.Next(1, 999):D3}",               // BrokerId
                $"C{rnd.Next(1, 9999):D4}",              // ClientId
                status[rnd.Next(status.Length)],        // Status
                created.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"), // CreatedTime
                updated.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"), // UpdatedTime
                rnd.Next(0, 50),                        // TradeCount
                (filled == 0 ? 0 : price + (rnd.NextDouble() - 0.5) * 2).ToString("F2", CultureInfo.InvariantCulture), // AvgTradePrice
                rnd.Next(0, qty - filled + 1),          // CancelledQty
                filled,                                 // FilledQty
                remaining,                              // RemainingQty
                "CASH",                                 // MarketSegment
                "EQUITY",                               // OrderCategory
                rnd.Next(0, 2) == 0 ? "N" : "Y",             // AlgoFlag
                rnd.Next(0, 2) == 0 ? 0 : rnd.NextInt64(1, 10_000_000), // ParentOrderId
                rnd.Next(0, 8),                          // ChildOrderCount
                rnd.Next(0, 1_000_000),                 // RiskLimitUsed
                rnd.Next(0, 1_000_000),                 // RiskLimitRemaining
                $"T{rnd.Next(1, 500):D3}",               // TraderId
                $"D{rnd.Next(1, 50):D2}",                // DeskId
                $"EX{rnd.Next(1, 9_999_999)}",          // ExchangeOrderId
                $"REF{rnd.Next(1, 9_999_999)}",         // ExternalRef
                $"SYS{rnd.Next(1, 5)}",                  // SourceSystem
                rnd.Next(1, 10),                        // Priority
                tif[rnd.Next(tif.Length)],              // TIF
                created.AddDays(rnd.Next(0, 90)).ToString("yyyy-MM-dd"), // ExpiryDate
                $"U{rnd.Next(1, 200):D3}",               // LastUpdateBy
                $"GW{rnd.Next(1, 5)}",                   // GatewayId
                venues[rnd.Next(venues.Length)],        // VenueCode
                "IN",                                   // Country
                "INR",                                  // Currency
                pbLow.ToString("F2", CultureInfo.InvariantCulture),  // PriceBandLow
                pbHigh.ToString("F2", CultureInfo.InvariantCulture), // PriceBandHigh
                rnd.Next(0, 2) == 0 ? "N" : "Y",             // CircuitBreakerHit
                rnd.Next(0, 2) == 0 ? "N" : "Y",             // AuctionFlag
                rnd.Next(0, 200_000),                   // IcebergTotalQty
                rnd.Next(0, 50_000),                    // IcebergDisclosedQty
                rnd.Next(0, 200_000),                   // IcebergRemaining
                $"OCO{rnd.Next(0, 5000)}",              // OCOGroupId
                (price * (0.95 + rnd.NextDouble() * 0.1)).ToString("F2", CultureInfo.InvariantCulture), // StopPrice
                rnd.Next(0, 2) == 0 ? "N" : "Y",             // TriggeredFlag
                updated.AddMilliseconds(rnd.Next(0, 2000)).ToString("yyyy-MM-ddTHH:mm:ss.fffZ"), // LastMatchedTime
                $"CUST{rnd.Next(1, 1_000_000)}",        // CustomField1
                $"CUST{rnd.Next(1, 1_000_000)}"         // CustomField2
            );
            sw.WriteLine(sb);
            if ((i & 0xFFFF) == 0) sw.Flush(); // periodic flush
        }
    }

    // ---------- TRADE BOOK (50 COLUMNS) ----------
    private static readonly string[] TradeHeader = new[]
    {
        "TradeId","OrderId","Symbol","Side","Price","Quantity","TradeTime","Exchange","BrokerId","ClientId",
        "CounterpartyId","CounterpartyBrokerId","CounterpartyOrderId","TradeType","SettlementDate","SettlementType","ClearingMemberId","ClearingStatus","TradeStatus","MatchEngineId",
        "VenueCode","MarketSegment","TradeCategory","AlgoFlag","ParentOrderId","TraderId","DeskId","ExchangeTradeId","ExternalRef","SourceSystem",
        "Priority","CreatedTime","UpdatedTime","Currency","Country","ClearingPrice","ClearingQty","Brokerage","Tax","NetAmount",
        "GrossAmount","TradeConfirmationId","TradeBatchId","ReconciliationFlag","LastUpdatedBy","GatewayId","AuctionFlag","CustomField1","CustomField2","CustomField3"
    };

    private static void GenerateTrades(string path, long rows)
    {
        var rnd = Random.Shared;
        string[] symbols = { "INFY", "TCS", "RELIANCE", "HDFCBANK", "ICICIBANK", "SBIN", "ITC", "LT", "HCLTECH", "WIPRO" };
        string[] sides = { "BUY", "SELL" };
        string[] venues = { "NSE", "BSE" };
        string[] ttypes = { "NORMAL", "BLOCK", "AUCTION" };
        string[] setTypes = { "T1", "T2", "T3" };

        using var fs = File.Open(path, FileMode.Create, FileAccess.Write, FileShare.Read);
        using var sw = new StreamWriter(fs, new UTF8Encoding(false));
        sw.WriteLine(string.Join(",", TradeHeader));

        var sb = new StringBuilder(512);
        var start = DateTime.UtcNow;

        for (long i = 1; i <= rows; i++)
        {
            var qty = rnd.Next(1, 100_000);
            var price = 1000 + rnd.NextDouble() * 4000;
            var tradeTime = start.AddMilliseconds(i);
            var gross = price * qty;
            var brokerage = Math.Round(gross * 0.0002, 2); // 2 bps
            var tax = Math.Round(gross * 0.0005, 2);        // 5 bps
            var net = Math.Round(gross - brokerage - tax, 2);

            sb.Clear();
            AppendCsv(sb,
                $"T{rnd.Next(1_000_000, 9_999_999)}",   // TradeId
                rnd.NextInt64(1, 9_000_000),            // OrderId
                symbols[rnd.Next(symbols.Length)],      // Symbol
                sides[rnd.Next(2)],                     // Side
                price.ToString("F2", CultureInfo.InvariantCulture), // Price
                qty,                                    // Quantity
                tradeTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),     // TradeTime
                venues[rnd.Next(venues.Length)],        // Exchange
                $"B{rnd.Next(1, 999):D3}",               // BrokerId
                $"C{rnd.Next(1, 9999):D4}",              // ClientId
                $"CP{rnd.Next(1, 9999):D4}",             // CounterpartyId
                $"CB{rnd.Next(1, 999):D3}",              // CounterpartyBrokerId
                $"O{rnd.Next(1, 9_999_999)}",           // CounterpartyOrderId
                ttypes[rnd.Next(ttypes.Length)],        // TradeType
                tradeTime.AddDays(rnd.Next(2, 5)).ToString("yyyy-MM-dd"), // SettlementDate
                setTypes[rnd.Next(setTypes.Length)],    // SettlementType
                $"CLRM{rnd.Next(1, 999):D3}",            // ClearingMemberId
                rnd.Next(0, 2) == 0 ? "PENDING" : "CLEARED", // ClearingStatus
                rnd.Next(0, 2) == 0 ? "CONFIRMED" : "PENDING", // TradeStatus
                $"ME{rnd.Next(1, 5)}",                   // MatchEngineId
                venues[rnd.Next(venues.Length)],        // VenueCode
                "CASH",                                 // MarketSegment
                "EQUITY",                               // TradeCategory
                rnd.Next(0, 2) == 0 ? "N" : "Y",             // AlgoFlag
                rnd.Next(0, 2) == 0 ? 0 : rnd.NextInt64(1, 10_000_000), // ParentOrderId
                $"T{rnd.Next(1, 500):D3}",               // TraderId
                $"D{rnd.Next(1, 50):D2}",                // DeskId
                $"TRD{rnd.Next(1, 9_999_999)}",         // ExchangeTradeId
                $"TRF{rnd.Next(1, 9_999_999)}",         // ExternalRef
                $"SYS{rnd.Next(1, 5)}",                  // SourceSystem
                rnd.Next(1, 10),                        // Priority
                tradeTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"), // CreatedTime
                tradeTime.AddMilliseconds(rnd.Next(0, 1000)).ToString("yyyy-MM-ddTHH:mm:ss.fffZ"), // UpdatedTime
                "INR",                                  // Currency
                "IN",                                   // Country
                price.ToString("F2", CultureInfo.InvariantCulture), // ClearingPrice
                qty,                                    // ClearingQty
                brokerage.ToString("F2", CultureInfo.InvariantCulture), // Brokerage
                tax.ToString("F2", CultureInfo.InvariantCulture),       // Tax
                net.ToString("F2", CultureInfo.InvariantCulture),       // NetAmount
                gross.ToString("F2", CultureInfo.InvariantCulture),     // GrossAmount
                $"CONF{rnd.Next(1, 9_999_999)}",        // TradeConfirmationId
                $"BATCH{rnd.Next(1, 9_999)}",           // TradeBatchId
                rnd.Next(0, 2) == 0 ? "N" : "Y",             // ReconciliationFlag
                $"U{rnd.Next(1, 200):D3}",               // LastUpdatedBy
                $"GW{rnd.Next(1, 5)}",                   // GatewayId
                rnd.Next(0, 2) == 0 ? "N" : "Y",             // AuctionFlag
                $"CUST{rnd.Next(1, 1_000_000)}",        // CustomField1
                $"CUST{rnd.Next(1, 1_000_000)}",        // CustomField2
                $"CUST{rnd.Next(1, 1_000_000)}"         // CustomField3
            );
            sw.WriteLine(sb);
            if ((i & 0xFFFF) == 0) sw.Flush();
        }
    }

    // CSV-safe append (quotes values that contain commas/quotes/newlines)
    private static void AppendCsv(StringBuilder sb, params object[] values)
    {
        for (int i = 0; i < values.Length; i++)
        {
            if (i > 0) sb.Append(',');
            var s = values[i]?.ToString() ?? string.Empty;
            bool needsQuote = s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0;
            if (needsQuote)
            {
                sb.Append('"');
                sb.Append(s.Replace("\"", "\"\""));
                sb.Append('"');
            }
            else
            {
                sb.Append(s);
            }
        }
    }
}
