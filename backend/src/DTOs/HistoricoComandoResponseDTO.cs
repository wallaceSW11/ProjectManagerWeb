namespace ProjectManagerWeb.src.DTOs;

public sealed record HistoricoComandoResponseDTO(
    string Data,
    string Status,
    string Descricao,
    string LinhaOriginal);
