// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

using System.Reflection;

namespace Microsoft.ServiceFabric.Actors.Remoting;

// Subclass of Assembly to enable mocking.
internal abstract class TestAssembly : Assembly { }
