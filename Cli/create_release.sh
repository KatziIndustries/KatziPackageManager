set -e


if [[ $1 == "" ]] then
    echo No version specified;
    exit;
fi

VERSION=$1

echo "Creating release for version $VERSION"


rm -rf vendor/Release   
mkdir -p vendor/Release
RELEASE_DIR=$(realpath vendor/Release)

cd ..

docker build --target export --output type=local,dest=./dist/linux-x64 .
docker build --build-arg ARCH=arm64 --target export --output type=local,dest=./dist/linux-arm64 .

KPM_BINARY=$(realpath ./dist/linux-x64/kpm)
KPM_ARM64_BINARY=$(realpath ./dist/linux-arm64/kpm)

# Create Tar Package

cd dist/linux-x64
tar -cvzf kpm-linux-x86_64.tar.gz kpm
KPM_TAR=$(realpath kpm-linux-x86_64.tar.gz)

cd ..

cd linux-arm64
tar -cvzf kpm-linux-aarch64.tar.gz kpm
KPM_ARM64_TAR=$(realpath kpm-linux-aarch64.tar.gz)

cd ../../Cli

mkdir -p vendor/Tar/$VERSION/x86_64
mkdir -p vendor/Tar/$VERSION/arm64

cp $KPM_TAR vendor/Tar/$VERSION/x86_64
cp $KPM_ARM64_TAR vendor/Tar/$VERSION/arm64

cp $KPM_TAR $RELEASE_DIR
cp $KPM_ARM64_TAR $RELEASE_DIR

# Create Katzi Package

cat << EOF > vendor/KatziPackage/metadata
Name: KatziPackageManager
Description: A manager for all your Katzi Packages
Version: $VERSION
Architecture: x86_64
Type: Application
Url: https://github.com/KatziIndustries/KatziPackageManager
EOF

cp $KPM_BINARY vendor/KatziPackage/files/usr/bin
kpm build vendor/KatziPackage

mv vendor/KatziPackage.kpg $RELEASE_DIR/KatziPackageManager.kpg

# Create Arch PKGBUILD

cat << EOF > vendor/Arch/PKGBUILD
pkgname=kpm
pkgver=$VERSION
pkgrel=1
pkgdesc="A manager for katzi packages"
arch=('x86_64')
url="https://github.com/KatziIndustries/KatziPackageManager"
license=('GPLv3')
depends=('sqlite')
makedepends=('curl' 'tar')
source=("https://github.com/KatziIndustries/KatziPackageManager/releases/download/kpm-\${pkgver}/kpm-linux-x86_64.tar.gz")
sha256sums=('SKIP')

build() {
    tar -xf kpm-linux-x86_64.tar.gz
}

package() {
    install -Dm755 "\$srcdir/kpm" \\
        "\$pkgdir/usr/bin/kpm"
}
EOF

cp vendor/Arch/PKGBUILD $RELEASE_DIR

# Create Debian Package

mkdir -p vendor/Debian/kpm_"$VERSION"_amd64
cp -a vendor/Debian/kpm_1.0.0_amd64/* vendor/Debian/kpm_"$VERSION"_amd64/.

cat << EOF > vendor/Debian/kpm_"$VERSION"_amd64/DEBIAN/control
Package: kpm
Version: $VERSION
Section: utils
Priority: optional
Architecture: amd64
Depends: libc6 (>= 2.31), libsqlite3-0
Maintainer: AaronoLW <aaron@katzi.org>
Description: A manager for all your Katzi Packages
EOF

cp $KPM_BINARY vendor/Debian/kpm_"$VERSION"_amd64/usr/local/bin

dpkg-deb --build --root-owner-group vendor/Debian/kpm_"$VERSION"_amd64
mv vendor/Debian/kpm_"$VERSION"_amd64.deb $RELEASE_DIR


# Create Fedora Package

cd  ./vendor/Fedora/
cp $KPM_TAR ./SOURCES

cat << EOF > SPECS/kpm.spec
%global debug_package %{nil}
%global __strip /bin/true

Name:           kpm
Version:        $VERSION
Release:        1%{?dist}
Summary:        A manager for all your katzi packages

License:        GPLv3
URL:            https://katzi.org
Source0:        https://github.com/KatziIndustries/KatziPackageManager/releases/download/kpm-$VERSION/kpm-linux-x86_64.tar.gz

Requires:       sqlite 

%description
The Katzi Package Manager installs Katzi packages :P

%prep
%setup -q -c -n %{name}-%{version}

%build
# nothing to build

%install
install -Dm755 kpm %{buildroot}%{_bindir}/kpm

%files
%{_bindir}/kpm

%changelog
* Sun Dec 13 2026 AaronoLW <aaron@katzi.org> - 1.0.0-1
- Initial package
EOF

./build.sh

rm SOURCES/*
rm -rf SRPMS

mv RPMS/x86_64/kpm-$VERSION-1.fc45.x86_64.rpm $RELEASE_DIR

rm $KPM_TAR
rm -rf vendor/Debian/kpm_"$VERSION"_amd64
