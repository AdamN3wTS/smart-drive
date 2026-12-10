using System;

namespace api.Dtos;

public class UserDto
{
    public Guid Id {get;set;}
    public string Name {get;set;}
    public string Email {get;set;}
    public bool IsTrial {get;set;}
    public int? FileLimit {get;set;}
}
