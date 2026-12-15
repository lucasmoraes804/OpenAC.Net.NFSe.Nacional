// ***********************************************************************
// Assembly         : OpenAC.Net.NFSe.Nacional
// Author           : Leonardo Santos
// Created          : 15-12-2026
//
// Last Modified By : Leonardo Santos
// Last Modified On : 15-12-2026
// ***********************************************************************
// <copyright file="RTCTpNFSeDebito.cs" company="OpenAC .Net">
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
/// Tipo da NFS-e de ajuste de débito (tpNFSeDebito, NT 009). Informado só quando finNFSe = 2.
/// </summary>
public enum RTCTpNFSeDebito
{
    /// <summary>
    /// 01 - Transferência de créditos para cooperativas.
    /// </summary>
    [DFeEnum("01")]
    TransferenciaCreditosCooperativas,

    /// <summary>
    /// 02 - Anulação de crédito por saídas imunes/isentas.
    /// </summary>
    [DFeEnum("02")]
    AnulacaoCreditoSaidasImunesIsentas,

    /// <summary>
    /// 03 - Débitos de notas fiscais não processadas na apuração.
    /// </summary>
    [DFeEnum("03")]
    DebitosNotasNaoProcessadas,

    /// <summary>
    /// 04 - Multa e juros.
    /// </summary>
    [DFeEnum("04")]
    MultaJuros,

    /// <summary>
    /// 05 - Transferência de crédito na sucessão.
    /// </summary>
    [DFeEnum("05")]
    TransferenciaCreditoSucessao,

    /// <summary>
    /// 06 - Pagamento antecipado.
    /// </summary>
    [DFeEnum("06")]
    PagamentoAntecipado
}
