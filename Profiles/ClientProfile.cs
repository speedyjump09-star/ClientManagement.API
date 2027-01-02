using AutoMapper;
using ClientManagement.API.DTOs;
using ClientManagement.API.Models;

namespace ClientManagement.API.Profiles;

public class ClientProfile : Profile
{
    public ClientProfile()
    {
        CreateMap<Client, ClientReadDto>();
        CreateMap<ClientCreateDto, Client>()
            .ForMember(d => d.RegistrationDate, o => o.Ignore());
    }
}
