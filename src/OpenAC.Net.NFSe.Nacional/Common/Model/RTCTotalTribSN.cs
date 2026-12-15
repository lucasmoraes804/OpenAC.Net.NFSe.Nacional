// ***********************************************************************
// Assembly         : OpenAC.Net.NFSe.Nacional
// Author           : Leonardo Santos
// Created          : 15-12-2026
//
// Last Modified By : Leonardo Santos
// Last Modified On : 15-12-2026
// ***********************************************************************
// <copyright file="RTCTotalTribSN.cs" company="OpenAC .Net">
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

namespace OpenAC.Net.NFSe.Nacional.Common.Model;

/// <summary>
/// Composição do valor do IBS e da CBS para o optante do Simples Nacional (gTribSN, NT 009).
/// Destacado só quando opSimpNac = 3 ou 4 e regApIBSCBSSN = 1 ou 2.
/// </summary>
public sealed partial class RTCTotalTribSN
{
    /// <summary>
    /// Alíquota do IBS total do Simples Nacional. Só vem quando o IBS é apurado pelo SN (regApIBSCBSSN = 1).
    /// </summary>
    [DFeElement(TipoCampo.De2, "pIBSSN", Min = 1, Max = 3, Ocorrencia = Ocorrencia.NaoObrigatoria)]
    public decimal? PercentualIBSSN { get; set; }

    /// <summary>
    /// Valor do IBS do Simples Nacional. Só vem quando o IBS é apurado pelo SN (regApIBSCBSSN = 1).
    /// </summary>
    [DFeElement(TipoCampo.De2, "vIBSSN", Min = 4, Max = 18, Ocorrencia = Ocorrencia.NaoObrigatoria)]
    public decimal? ValorIBSSN { get; set; }

    /// <summary>
    /// Alíquota da CBS do Simples Nacional.
    /// </summary>
    [DFeElement(TipoCampo.De2, "pCBSSN", Min = 1, Max = 3, Ocorrencia = Ocorrencia.Obrigatoria)]
    public decimal PercentualCBSSN { get; set; }

    /// <summary>
    /// Valor da CBS do Simples Nacional.
    /// </summary>
    [DFeElement(TipoCampo.De2, "vCBSSN", Min = 4, Max = 18, Ocorrencia = Ocorrencia.Obrigatoria)]
    public decimal ValorCBSSN { get; set; }
}
