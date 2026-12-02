namespace Services;

using DTOs;
using Models;
using Models.Enums;

public static class NatelMapper
{
    public static NatelSealDto ToDto(ServiceClassification? classification)
    {
        if (classification is not { } value)
        {
            return new NatelSealDto();
        }

        var template = NatelSeal.Template(value);
        return new NatelSealDto
        {
            HasSeal = true,
            Classification = value,
            Label = NatelSeal.Label(value),
            Template = new NatelTemplateDto { Title = template.Title, Statement = template.Statement }
        };
    }
}
