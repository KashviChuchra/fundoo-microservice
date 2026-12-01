namespace Fundoo.User.Application.Models;

public sealed record GoogleUserInfo(string Subject,string Email,string FirstName,string LastName,bool EmailVerified);

// record vs class
// record - data transfered between requests like dto

// class - contains methods also

// dto - request  models
// dao - response models