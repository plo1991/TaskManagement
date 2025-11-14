using AutoMapper;
using TaskManagement.API.DTOs;
using TaskManagement.API.Models;
using TaskEntity = TaskManagement.API.Models.Task;

namespace TaskManagement.API.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<TaskEntity, TaskDto>()
            .ForMember(dest => dest.Comments, opt => opt.MapFrom(src => src.Comments))
            .ForMember(dest => dest.History, opt => opt.MapFrom(src => src.History));

        CreateMap<Comment, CommentDto>();
        CreateMap<TaskHistory, TaskHistoryDto>();
    }
}

