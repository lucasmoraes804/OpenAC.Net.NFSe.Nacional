// ***********************************************************************
// Assembly         : OpenAC.Net.NFSe.Nacional
// Author           : Leonardo Santos
// Created          : 15-12-2026
//
// Last Modified By : Leonardo Santos
// Last Modified On : 15-12-2026
// ***********************************************************************
// <copyright file="RTCInfoPgto.cs" company="OpenAC .Net">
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
using OpenAC.Net.DFe.Core.Serializer;
using OpenAC.Net.NFSe.Nacional.Common.Types;

namespace OpenAC.Net.NFSe.Nacional.Common.Model;

/// <summary>
/// Pagamento vinculado à NFS-e (gPgtoVinc/pgto, NT 009).
/// </summary>
public sealed partial class RTCInfoPgto
{
    /// <summary>
    /// Numerador único do pagamento dentro do grupo.
    /// </summary>
    [DFeElement(TipoCampo.Int, "nPag", Min = 1, Max = 3, Ocorrencia = Ocorrencia.Obrigatoria, Ordem = 1)]
    public int NumeroPagamento { get; set; }

    /// <summary>
    /// Identificador da transação financeira. Não pode se repetir dentro do grupo.
    /// </summary>
    [DFeElement(TipoCampo.Str, "idTransacao", Min = 2, Max = 35, Ocorrencia = Ocorrencia.Obrigatoria, Ordem = 2)]
    public string IdTransacao { get; set; } = string.Empty;

    /// <summary>
    /// Meio de pagamento utilizado.
    /// </summary>
    [DFeElement(TipoCampo.Enum, "tpMeioPgto", Ocorrencia = Ocorrencia.Obrigatoria, Ordem = 3)]
    public RTCTpMeioPgto MeioPagamento { get; set; }

    /// <summary>
    /// CNPJ completo de quem recebe o pagamento do adquirente, que pode ser diferente do fornecedor.
    /// Aceita CNPJ alfanumérico; a formatação informada é descartada.
    /// </summary>
    [DFeElement(TipoCampo.Str, "CNPJReceb", Min = 14, Max = 14, Ocorrencia = Ocorrencia.Obrigatoria, Ordem = 4)]
    public string CNPJRecebedor
    {
        get;
        set => field = value.SomenteAlfanumerico() ?? string.Empty;
    } = string.Empty;

    /// <summary>
    /// CNPJ base (8 posições) da instituição financeira ou de pagamento usada pelo recebedor.
    /// </summary>
    [DFeElement(TipoCampo.Str, "CNPJBasePSP", Min = 8, Max = 8, Ocorrencia = Ocorrencia.Obrigatoria, Ordem = 5)]
    public string CNPJBasePSP
    {
        get;
        set => field = value.SomenteAlfanumerico() ?? string.Empty;
    } = string.Empty;
}
