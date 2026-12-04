using MusicSchool.Web.Services;

namespace MusicSchool.Web.ViewModels;

/// <summary>Дані для модального вікна підтвердження видалення: наслідки та адреса POST-запиту.</summary>
public record DeleteConfirmVm(DeleteImpactService.Impact Impact, string PostUrl);
