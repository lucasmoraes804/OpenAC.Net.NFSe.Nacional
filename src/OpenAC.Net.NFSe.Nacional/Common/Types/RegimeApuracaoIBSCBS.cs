// ***********************************************************************
// Assembly         : OpenAC.Net.NFSe.Nacional
// Author           : Leonardo Santos
// Created          : 15-12-2026
//
// Last Modified By : Leonardo Santos
// Last Modified On : 15-12-2026
// ***********************************************************************
// <copyright file="RegimeApuracaoIBSCBS.cs" company="OpenAC .Net">
// The MIT License (MIT)
// Copyright (c) 2014-2026 Grupo OpenAC.Net
//
// Permission is hereby granted, free of charge, to any person obtaining
// a copy of this software and associated documentation files (the "Software"),
// to deal in the Software without restriction, including without limitation
// the rights to use, copy, modify, merge, publish, distribute, sublicense,
// and/or sell copies of the Software, and to permit persons to whom the
// Software is furnished to do so, subject to the following conditions:
// The above copyright notice and this permission notice shall be
// included in all copies or substantial portions of the Software.
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
// EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
// MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.
// IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM,
// DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE,
// ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER
// DEALINGS IN THE SOFTWARE.
// </copyright>
// ***********************************************************************

using OpenAC.Net.DFe.Core.Attributes;

namespace OpenAC.Net.NFSe.Nacional.Common.Types;

/// <summary>
/// Regime de apuração do IBS e da CBS para o optante do Simples Nacional (regApIBSCBSSN, NT 009).
/// </summary>
public enum RegimeApuracaoIBSCBS
{
    /// <summary>
    /// IBS e CBS apurados pelo Simples Nacional.
    /// </summary>
    [DFeEnum("1")]
    IBSCBSPeloSN,

    /// <summary>
    /// CBS apurada pelo Simples Nacional e IBS apurado pelo regime regular (contribuinte que ultrapassou os sublimites da LC 123/2006).
    /// </summary>
    [DFeEnum("2")]
    CBSPeloSNIBSRegular,

    /// <summary>
    /// IBS e CBS apurados pelo regime regular.
    /// </summary>
    [DFeEnum("3")]
    IBSCBSRegular
}
