using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace OpenAC.Net.NFSe.Nacional.Common.Model;

/// <summary>
/// Retenção do ISSQN pelo tomador pessoa jurídica prevista no art. 6º, § 2º, II da LC 116/2003,
/// conforme habilitada pelo município.
/// </summary>
public sealed class RetencaoArtigoSexto
{
    /// <summary>Indica se o município habilitou a retenção do art. 6º.</summary>
    [JsonPropertyName("habilitado")]
    public bool Habilitado { get; set; }

    /// <summary>Períodos de vigência da habilitação.</summary>
    [JsonPropertyName("historico")]
    public List<VigenciaParametroMunicipal> Historico { get; set; } = [];

    /// <summary>Indica se a retenção do art. 6º está habilitada e vigente na data de competência.</summary>
    /// <param name="competencia">Data de competência da DPS.</param>
    /// <returns><see langword="true"/> quando habilitada e com algum período vigente na competência.</returns>
    public bool Vigente(DateTime competencia) => Habilitado && Historico.Any(x => x.Vigente(competencia));
}
