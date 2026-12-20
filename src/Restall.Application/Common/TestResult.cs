// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Restall.Application.Common;

public sealed record Success;

public sealed record Success<TValue>(TValue Value);

public sealed record Partial<TValue>(TValue Value);

public sealed record Failure<TFailure>(TFailure Reason);

public readonly union TestResult<TFailure>(Success, Failure<TFailure>);

public readonly union TestPartialResult<TValue, TFailure>(Success<TValue>, Partial<TValue>, Failure<TFailure>);
