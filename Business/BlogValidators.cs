using FluentValidation;
using MyWebSite.Models;
using R = MyWebSite.Business.BlogRules;
using static MyWebSite.Business.Rule;

namespace MyWebSite.Business
{
    // Lengths are checked on trimmed values (see Rule below).
    // Database checks (slug/name already used, category exists) run in the stored procedures and come back as field errors.
    public class AdminBlogPostValidator : AbstractValidator<BlogPostForm>
    {
        public AdminBlogPostValidator()
        {
            RuleFor(x => x.Title)
                .Must(NotBlank).WithMessage(R.TitleRequired)
                .Must(v => Len(v) == 0 || Len(v) >= R.TitleMin && Len(v) <= R.TitleMax).WithMessage(R.TitleLength);

            RuleFor(x => x.Slug)
                .Must(v => Len(v) <= R.SlugMax).WithMessage(R.SlugLength);

            RuleFor(x => x.Summary)
                .Must(NotBlank).WithMessage(R.SummaryRequired)
                .Must(v => Len(v) == 0 || Len(v) >= R.SummaryMin && Len(v) <= R.SummaryMax).WithMessage(R.SummaryLength);

            RuleFor(x => x.ContentMarkdown)
                .Must(NotBlank).WithMessage(R.ContentRequired)
                .Must(v => Len(v) <= R.ContentMax).WithMessage(R.ContentLength);

            RuleFor(x => x.Tags)
                .MaximumLength(R.TagsFieldMax).WithMessage(R.TagsLength)
                .Must(t => R.SplitTags(t).Length <= R.TagCountMax).WithMessage(R.TagCount)
                .Must(t => R.SplitTags(t).All(tag => tag.Length <= R.TagMax)).WithMessage(R.TagLength);

            RuleFor(x => x.CategoryId)
                .GreaterThan(0).When(x => x.CategoryId != null).WithMessage(R.CategoryInvalid);
        }
    }

    public class AdminBlogCategoryValidator : AbstractValidator<BlogCategoryForm>
    {
        public AdminBlogCategoryValidator()
        {
            RuleFor(x => x.Name)
                .Must(NotBlank).WithMessage(R.CategoryNameRequired)
                .Must(v => Len(v) == 0 || Len(v) >= R.CategoryNameMin && Len(v) <= R.CategoryNameMax).WithMessage(R.CategoryNameLength);

            RuleFor(x => x.Slug)
                .Must(v => Len(v) <= R.CategorySlugMax).WithMessage(R.CategorySlugLength);

            RuleFor(x => x.Description)
                .Must(v => Len(v) <= R.CategoryDescriptionMax).WithMessage(R.CategoryDescriptionLength);

            RuleFor(x => x.SortOrder)
                .InclusiveBetween(R.CategorySortMin, R.CategorySortMax).WithMessage(R.CategorySortRange);
        }
    }

    public class BlogCommentValidator : AbstractValidator<BlogCommentForm>
    {
        public BlogCommentValidator()
        {
            RuleFor(x => x.Name)
                .Must(NotBlank).WithMessage(R.CommentNameRequired)
                .Must(v => Len(v) == 0 || Len(v) >= R.CommentNameMin && Len(v) <= R.CommentNameMax).WithMessage(R.CommentNameLength)
                .Must(v => Len(v) == 0 || NamePattern.IsMatch(v!.Trim())).WithMessage(R.CommentNamePatternMessage);

            RuleFor(x => x.Body)
                .Must(NotBlank).WithMessage(R.CommentBodyRequired)
                .Must(v => Len(v) == 0 || Len(v) >= R.CommentBodyMin && Len(v) <= R.CommentBodyMax).WithMessage(R.CommentBodyLength);
        }

        private static readonly System.Text.RegularExpressions.Regex NamePattern = new(R.CommentNamePattern, System.Text.RegularExpressions.RegexOptions.Compiled);
    }

    // Checks on trimmed values (the same as form-rules.js; controllers save trimmed values).
    internal static class Rule
    {
        public static int Len(string? v) => (v ?? string.Empty).Trim().Length;
        public static bool NotBlank(string? v) => !string.IsNullOrWhiteSpace(v);
    }
}
