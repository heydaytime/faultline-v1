# New Naming Convention
snake_case for everything except c# class which is PascalCase

This includes folders, files, scenes, you name it.

# Major Project File Restructuring (AS OF 08 JAN 26)
I changed the file structure. Also added a demo menu screen where you can set the seed. 
⚠️ if the project is failing to rebuild... delete the mono folder in .godot btw. Godot is probably not expecting such a major folder restructuring.
Also im deleting the Scripts_Outdated folder. We have it in the commit history if we ever need it back.


# Faultline Project Specification (AS OF 04 JAN 26)

- Core game mechanics (for eg. mostly AI stuff) will be in C#
- Everything else (UI, Game animation stuff, etc) will be in GDScript

**Reason for C#**: I don't want to write mission critical code in a python looking ripoff language. GDScript uses fking identations. bruh wtf?
**Reason for GDScript**: GDScript seems to be more newbie friendly. We are probably gonna be shit at programming fking Godot movement mechanics stuff anyway, so better to go with smthg that has tons of YouTube tutorials present.

Godot has pretty strong cross language support, so I don't think this will be a problem.
