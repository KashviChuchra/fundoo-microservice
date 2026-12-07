using Fundoo.Notes.Application.Interfaces;
using Fundoo.Notes.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Fundoo.Notes.Application;


public static class NotesApplicationExtensions
{
    public static IServiceCollection AddNotesApplication(this IServiceCollection services)
    {
        services.AddScoped<INoteService, NoteService>();
        services.AddScoped<ILabelService, LabelService>();

        return services;
    }
}
// IServiceCollection       = interface used to register services in DI container,
// Instead of creating the object manually: We register the dependency in the DI container.
// builder.Services is an IServiceCollection

// internally ?


// Program.cs (builder.Services.AddScoped<INotesService,NotesService>) ---->
//      Registration DI Container Stores service registration information        ---->
//          NotesController Receives INotesService through constructor injection.