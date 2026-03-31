namespace TaskManager.Domain.Enums;

public enum TicketStatus
{
    Open = 1,        // Açık — talep oluşturuldu, henüz yanıtlanmadı
    Answered = 2,    // Yanıtlandı — destek ekibi cevap verdi
    UnderReview = 3, // İnceleniyor — sorun teknik inceleme sürecinde
    Closed = 4       // Çözüldü — sorun çözüldü, talep kapatıldı
}
