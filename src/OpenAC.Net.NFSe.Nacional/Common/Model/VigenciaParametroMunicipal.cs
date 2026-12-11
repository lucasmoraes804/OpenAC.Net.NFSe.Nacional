using System;
using System.Text.Json.Serialization;

namespace OpenAC.Net.NFSe.Nacional.Common.Model;

/// <summary>Período de vigência de um parâmetro cadastrado pelo município.</summary>
public sealed class VigenciaParametroMunicipal
{
    /// <summary>Data de início da vigência.</summary>
    [JsonPropertyName("dataInicioVigencia")]
    public DateTime DataInicioVigencia { get; set; }

    /// <summary>Data de fim da vigência; <c>null</c> quando a vigência está em aberto.</summary>
    [JsonPropertyName("dataFimVigencia")]
    public DateTime? DataFimVigencia { get; set; }

    /// <summary>Indica se a data de competência está dentro da vigência, com início e fim inclusivos.</summary>
    /// <param name="competencia">Data de competência da DPS.</param>
    /// <returns><see langword="true"/> quando a competência está dentro da vigência.</returns>
    public bool Vigente(DateTime competencia) => EstaVigente(DataInicioVigencia, DataFimVigencia, competencia);

    internal static bool EstaVigente(DateTime inicio, DateTime? fim, DateTime competencia) =>
        inicio.Date <= competencia.Date && (fim is null || competencia.Date <= fim.Value.Date);
}
