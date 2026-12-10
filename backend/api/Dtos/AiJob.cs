namespace api.Dtos;

// jedno zadanie dla AI: który plik dodać do wyszukiwarki
public record AiJob(string FileUrl,string FileId,string ContentType,string UserId);
