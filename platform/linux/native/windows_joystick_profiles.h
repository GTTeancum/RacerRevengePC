#pragma once
// Windows joystick profiles are opt-in. SDL continues to own hotplug, port
// assignment, input events and the translation to the game's usual pad input.
#include <cwchar>
#include <filesystem>
#include <map>
#include <string>
#include <vector>
namespace rr::platform {
struct JoystickProfiles {
    struct Profile { std::string mapping; int deadZone; };
    std::map<std::string,Profile,std::less<>> devices;
    std::string first;
    void load() {
        wchar_t exe[32768];
        const auto length=GetModuleFileNameW(nullptr,exe,32768);
        if(!length||length>=32768)return;
        const auto ini=std::filesystem::path(exe).parent_path()/L"RacerRevengePC.ini";
        wchar_t selected[34]{};
        if(GetPrivateProfileStringW(L"Controls",L"Player1Joystick",L"",selected,34,ini.c_str())==32){
            const std::wstring guid(selected);
            if(guid.find_first_not_of(L"0123456789abcdef")==std::wstring::npos)first.assign(guid.begin(),guid.end());
        }
        std::vector<wchar_t> rows(32768);
        const auto n=GetPrivateProfileSectionW(L"Joysticks",rows.data(),static_cast<DWORD>(rows.size()),ini.c_str());
        if(n>=rows.size()-2)return;
        for(const wchar_t* row=rows.data();*row;row+=std::wcslen(row)+1){
            std::wstring value(row);
            if(value.size()<36||value[32]!=L'='||value.find_first_not_of(L"0123456789abcdef")!=32)continue;
            const auto bar=value.find(L'|',33);
            if(bar==std::wstring::npos||bar==33||bar>35||bar+1==value.size())continue;
            const auto percent=value.substr(33,bar-33);
            if(percent.find_first_not_of(L"0123456789")!=std::wstring::npos)continue;
            const int zone=std::stoi(percent);
            if(zone>30)continue;
            const auto fields=value.substr(bar+1);
            if(fields.find_first_not_of(L"abcdefghijklmnopqrstuvwxyz0123456789.,:~+-")!=std::wstring::npos)continue;
            const std::string guid(value.begin(),value.begin()+32);
            devices.emplace(guid,Profile{guid+",Racer Revenge joystick,"+std::string(fields.begin(),fields.end())+",",zone});
        }
    }
};
}
