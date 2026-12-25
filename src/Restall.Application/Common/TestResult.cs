// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;

namespace Restall.Application.Common;

public sealed record Success;

public sealed record Success<TValue>(TValue Value) where TValue : notnull;

public sealed record Partial<TValue>(TValue Value) where TValue : notnull;

public sealed record Failure<TFailure>(TFailure Reason) where TFailure : notnull;

public readonly union TestResult<TFailure>(Success, Failure<TFailure>) where TFailure : notnull;

public readonly union TestPartialResult<TValue, TFailure>(Success<TValue>, Partial<TValue>, Failure<TFailure>)
    where TValue : notnull
    where TFailure : notnull;

public readonly union TestResult<TValue, TFailure>(Success<TValue>, Failure<TFailure>)
    where TValue : notnull
    where TFailure : notnull
{
    public bool IsFailure([NotNullWhen(true)] out TFailure? failure, [NotNullWhen(false)] out TValue? value)
    {
        if (this is Failure<TFailure>(var reason))
        {
            failure = reason;
            value = default;

            return true;
        }

        if (this is Success<TValue>(var result))
        {
            failure = default;
            value = result;

            return false;
        }

        throw new InvalidOperationException("An empty result holds neither a value nor a failure.");
    }
}

public static class TestResult
{
    private static readonly Success s_success = new();

    public static Success Ok() => s_success;

    public static Success<TValue> Ok<TValue>(TValue value) where TValue : notnull => new(value);

    public static Partial<TValue> Partial<TValue>(TValue value) where TValue : notnull => new(value);
}
