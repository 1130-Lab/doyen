// Copyright 2026 1130 Lab, LLC
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;

namespace Doyen.SimClient;

/// <summary>Conversions between wire formats (decimal strings, epoch nanoseconds) and .NET types.</summary>
public static class Wire
{
    public static decimal ToDecimal(string? value) =>
        string.IsNullOrEmpty(value) ? 0m : decimal.Parse(value, NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture);

    public static decimal? ToNullableDecimal(string? value) =>
        string.IsNullOrEmpty(value) ? null : ToDecimal(value);

    public static string ToWire(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    public static string ToWire(decimal? value) => value is { } v ? ToWire(v) : string.Empty;

    public static DateTimeOffset ToDateTime(long unixNs) =>
        DateTimeOffset.UnixEpoch.AddTicks(unixNs / 100);

    public static long ToUnixNs(DateTimeOffset time) =>
        (time - DateTimeOffset.UnixEpoch).Ticks * 100;
}
