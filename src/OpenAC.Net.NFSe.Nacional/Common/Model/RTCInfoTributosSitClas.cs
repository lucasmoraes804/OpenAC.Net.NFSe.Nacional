// ***********************************************************************
// Assembly     : OpenAC.Net.NFSe.Nacional
// Author       : RGG
// Created      : 15-11-2025
//
// Last Modified By : RGG
// Last Modified On : 15-11-2025
// ***********************************************************************
// <copyright file="RTCInfoTributosSitClas.cs" company="OpenAC .Net">
//        The MIT License (MIT)
//  Copyright (c) 2014-2023 Grupo OpenAC.Net
// </copyright>
// ***********************************************************************

using System.Collections.Generic;
using OpenAC.Net.DFe.Core.Attributes;
using OpenAC.Net.DFe.Core.Collection;
using OpenAC.Net.DFe.Core.Serializer;

namespace OpenAC.Net.NFSe.Nacional.Common.Model;

/// <summary>
/// Grupo de informações relacionadas ao IBS e à CBS.
/// </summary>
public sealed partial class RTCInfoTributosSitClas : DFeParentItem<RTCInfoTributosSitClas, InfDps>
{
    /// <summary>
    /// Código de Situação Tributária do IBS e da CBS (leiaute da NT 004).
    /// </summary>
    [DFeElement(TipoCampo.Str, "CST", Min = 3, Max = 3, Ocorrencia = Ocorrencia.Obrigatoria, Ordem = 1)]
    public string CodigoSituacaoTributaria { get; set; } = string.Empty;

    /// <summary>
    /// Código de Classificação Tributária do IBS e da CBS (leiaute da NT 004).
    /// </summary>
    [DFeElement(TipoCampo.Str, "cClassTrib", Min = 6, Max = 6, Ocorrencia = Ocorrencia.Obrigatoria, Ordem = 2)]
    public string CodigoClassificacaoTributaria { get; set; } = string.Empty;

    /// <summary>
    /// Código e Classificação do Crédito Presumido: IBS e CBS.
    /// </summary>
    [DFeElement(TipoCampo.Str, "cCredPres", Min = 2, Max = 2, Ocorrencia = Ocorrencia.NaoObrigatoria, Ordem = 3)]
    public string? CodigoCreditoPresumido { get; set; }

    /// <summary>
    /// Valores do IBS e da CBS a ajustar nas notas de ajuste (gIBSCBSAjuste, NT 009).
    /// </summary>
    [DFeElement("gIBSCBSAjuste", Ocorrencia = Ocorrencia.NaoObrigatoria, Ordem = 4)]
    public RTCInfoTributosAjuste? GrupoAjuste { get; set; }

    /// <summary>
    /// Grupo de informações da Tributação Regular.
    /// </summary>
    [DFeElement("gTribRegular", Ocorrencia = Ocorrencia.NaoObrigatoria, Ordem = 5)]
    public RTCInfoTributosTribRegular? GrupoTributacaoRegular { get; set; }

    /// <summary>
    /// Grupo de informações relacionadas ao diferimento para IBS e CBS.
    /// </summary>
    [DFeElement("gDif", Ocorrencia = Ocorrencia.NaoObrigatoria, Ordem = 6)]
    public RTCInfoTributosDif? GrupoDiferimento { get; set; }

    /// <summary>
    /// Estorno de créditos do IBS e da CBS (gEstornoCred, NT 009).
    /// </summary>
    [DFeElement("gEstornoCred", Ocorrencia = Ocorrencia.NaoObrigatoria, Ordem = 7)]
    public RTCInfoTributosEstornoCred? GrupoEstornoCredito { get; set; }

    /// <summary>
    /// NFS-e de pagamento antecipado referenciadas para abatimento (gPagAntecipado, NT 009).
    /// </summary>
    [DFeCollection("gPagAntecipado", MinSize = 1, MaxSize = 99, Ocorrencia = Ocorrencia.NaoObrigatoria, Ordem = 8)]
    [DFeItem(typeof(string), "refNFSe")]
    public List<string>? PagamentoAntecipado { get; set; }

    internal bool ShouldSerializeCodigoSituacaoTributaria() => !(Parent?.UsarLeiauteNt009 ?? true);

    internal bool ShouldSerializeCodigoClassificacaoTributaria() => !(Parent?.UsarLeiauteNt009 ?? true);

    internal bool ShouldSerializePagamentoAntecipado() => PagamentoAntecipado is { Count: > 0 };
}
