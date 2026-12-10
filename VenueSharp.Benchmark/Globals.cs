using System;
using System.Collections.Generic;
using System.Text;

namespace VenueSharp.Benchmark
{
    public static class Globals
    {
        private static readonly Dictionary<string, uint> SymbolToInstrumentIdTable =
            new Dictionary<string, uint>();
        private static SemaphoreSlim _instrumentIdTableLock = new SemaphoreSlim(1, 1);

        private static readonly Dictionary<uint, string> InstrumentIdToSymbolTable =
            new Dictionary<uint, string>();
        private static SemaphoreSlim _instrumentIdSymbolLock = new SemaphoreSlim(1, 1);

        private static readonly Dictionary<uint, byte[]> InstrumentIdToBytesTable =
            new Dictionary<uint, byte[]>();
        private static SemaphoreSlim _instrumentIdBytesLock = new SemaphoreSlim(1, 1);

        public const ulong SCALAR = (ulong)1e+8;

        public static uint GetInstrumentId(string symbol)
        {
            _instrumentIdTableLock.Wait();
            try
            {
                if (!SymbolToInstrumentIdTable.TryGetValue(symbol, out uint instrumentId))
                {
                    instrumentId = (uint)SymbolToInstrumentIdTable.Count + 1;
                    InstrumentIdToSymbolTable.Add(instrumentId, symbol);
                    SymbolToInstrumentIdTable[symbol] = instrumentId;
                }
                return instrumentId;
            }
            finally
            {
                _instrumentIdTableLock.Release();
            }
        }

        public static string GetSymbol(uint instrumentId)
        {
            _instrumentIdSymbolLock.Wait();
            try
            {
                if (InstrumentIdToSymbolTable.TryGetValue(instrumentId, out string? symbol))
                {
                    return symbol;
                }
                throw new KeyNotFoundException(
                    $"Instrument ID {instrumentId} not found in symbol table."
                );
            }
            finally
            {
                _instrumentIdSymbolLock.Release();
            }
        }

        public static byte[] GetInstrumentIdBytes(uint instrumentId)
        {
            _instrumentIdBytesLock.Wait();
            try
            {
                if (
                    !InstrumentIdToBytesTable.TryGetValue(
                        instrumentId,
                        out byte[]? instrumentIdBytes
                    )
                )
                {
                    instrumentIdBytes = BitConverter.GetBytes(instrumentId);
                    InstrumentIdToBytesTable[instrumentId] = instrumentIdBytes;
                }
                return instrumentIdBytes;
            }
            finally
            {
                _instrumentIdBytesLock.Release();
            }
        }
    }
}
