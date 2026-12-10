/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using Serilog;

namespace CrossExchange.Doyen.Models
{
    internal class DoyenMasterDepthOfBook
    {
        private static readonly ILogger _logger = Log.ForContext<DoyenMasterDepthOfBook>();
        
        internal event MarkPriceChanged? MarkPriceChangedEvent;
        internal delegate void MarkPriceChanged(decimal price);

        private SemaphoreSlim _lock = new SemaphoreSlim(1, 1);
        internal Dictionary<CEExchangeType, CEBook> BooksByExchangeTable { get; }
        internal Dictionary<CEExchangeType, CECondensedBook> BooksCondensedByExchangeTable { get; }
        internal CondensedBookType CondenseType { get; private set; } = CondensedBookType.None;
        internal decimal LevelSize { get; private set; }
        private decimal _lastMarkPrice = 0m;
        internal decimal MarkPrice { get; private set; }
        internal int MaximumDepth { get; private set; }

        internal DoyenMasterDepthOfBook()
        {
            BooksByExchangeTable = new Dictionary<CEExchangeType, CEBook>();
            BooksCondensedByExchangeTable = new Dictionary<CEExchangeType, CECondensedBook>();
            _logger.Debug("Created DoyenMasterDepthOfBook instance");
        }

        internal void SetCondenseParameters(CondensedBookType condenseType, decimal levelSize, int maximumDepth)
        {
            _logger.Debug("Setting condense parameters: Type={CondenseType}, LevelSize={LevelSize}, MaxDepth={MaximumDepth}", 
                condenseType, levelSize, maximumDepth);
                
            Clear();
            AcquireLock();
            try
            {
                CondenseType = condenseType;
                LevelSize = levelSize;
                MaximumDepth = maximumDepth;
            }
            finally
            {
                ReleaseLock();
            }
        }

        internal void Clear()
        {
            _logger.Debug("Clearing depth of book data");
            
            AcquireLock();
            try
            {
                BooksByExchangeTable.Clear();
                BooksCondensedByExchangeTable.Clear();
            }
            finally
            {
                ReleaseLock();
            }
        }

        internal int Update(CEBook book)
        {
            AcquireLock();
            try
            {
                CECondensedBook? condensedBook = null;
                if (!BooksByExchangeTable.TryGetValue(book.Exchange, out var exchangeBook))
                {
                    exchangeBook = book;
                    BooksByExchangeTable.Add(book.Exchange, book);
                }
                if (CondenseType != CondensedBookType.None)
                {
                    if (BooksCondensedByExchangeTable.TryGetValue(book.Exchange, out condensedBook) == false)
                    {
                        condensedBook = new CECondensedBook(book.Exchange, CondenseType, LevelSize, MaximumDepth);
                        BooksCondensedByExchangeTable.Add(book.Exchange, condensedBook);
                        _logger.Debug("Added new book for exchange {Exchange} with {BidCount} bids and {AskCount} asks",
                            book.Exchange, book.Bids.Count, book.Asks.Count);
                    }
                    else
                    {
                        condensedBook = BooksCondensedByExchangeTable[book.Exchange];

                        if (condensedBook.Type != CondenseType)
                        {
                            condensedBook.Type = CondenseType;
                        }
                        if (condensedBook.LevelSize != LevelSize || condensedBook.BookDepth != MaximumDepth)
                        {
                            condensedBook.UpdateSettings(MaximumDepth, LevelSize);
                        }
                    }
                    if (book.Asks.Count > 0 && book.Bids.Count > 0)
                    {
                        book.AcquireLock();
                        try
                        {
                            condensedBook.CondenseBooks(book);
                        }
                        finally
                        {
                            book.ReleaseLock();
                        }
                    }
                }
                _lastMarkPrice = MarkPrice;
                try
                {
                    MarkPrice = BooksByExchangeTable.Values.Average(t => (t.BestBid + t.BestAsk) / 2);
                    if (_lastMarkPrice != MarkPrice)
                    {
                        MarkPriceChangedEvent?.Invoke(MarkPrice);
                    }
                    return BooksByExchangeTable.Count;
                }
                catch
                {
                    _logger.Warning("Failed to calculate mark price from {ExchangeCount} exchanges", BooksByExchangeTable.Count);
                    MarkPrice = 0m;
                    return 0;
                }
            }
            finally
            {
                ReleaseLock();
            }
        }

        internal void AcquireLock()
        {
            _lock.Wait();
        }

        internal void ReleaseLock()
        {
            _lock.Release();
        }
    }
}
