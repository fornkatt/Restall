// SPDX-FileCopyrightText: 2026 Johan Lager & Kristofer Sell & Filip Klaic
// SPDX-License-Identifier: GPL-3.0-or-later

namespace Restall.Application.Common;

public sealed record Success;

public sealed record Failure<TFailure>(TFailure Reason);

public union TestResult<TFailure>(Success, Failure<TFailure>);
