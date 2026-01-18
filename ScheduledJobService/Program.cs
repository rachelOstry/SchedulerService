using Microsoft.EntityFrameworkCore;
using ScheduledJobService.Data;
using  ScheduledJobService.Models;
using ScheduledJobService.Services;
using System;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});

builder.Services.AddDbContext<JobsDbContext>(options =>
    options.UseSqlite("Data Source=Data/jobs.db"));

builder.Services.AddHostedService<JobSchedulerService>();


builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
